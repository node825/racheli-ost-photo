using System.Globalization;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;
using SkiaSharp;

namespace RacheliOstPhoto.Infrastructure.Media;

/// <summary>
/// The SkiaSharp implementation of <see cref="IImageProcessor"/>: decode once into sRGB, turn the
/// pixels upright, then resize and encode the three WebP variants. Nothing of the original survives except its
/// pixels: Skia's WebP encoder writes no EXIF, XMP or IPTC, so camera, capture time and GPS position are gone by
/// construction rather than by a stripping step. Stateless, hence a singleton.
/// </summary>
internal sealed class SkiaSharpProcessor : IImageProcessor
{
    /// <summary>Lossy WebP at quality 82: clean portraits at a fraction of the JPEG size.</summary>
    private const int WebpQuality = 82;

    /// <summary>
    /// Decompression-bomb guard. A few hundred bytes of PNG can declare 30000 x 30000 pixels and ask for 3.6 GB of
    /// memory; the header is checked before any pixel is allocated. 80 megapixels is above any phone or camera the
    /// site will see and costs at most 320 MB to decode.
    /// </summary>
    private const long MaxPixels = 80_000_000;

    /// <summary>Side of the small copy the average colour is read from.</summary>
    private const int SwatchSize = 16;

    private static readonly SKWebpEncoderOptions WebpOptions = new(SKWebpEncoderCompression.Lossy, WebpQuality);

    /// <summary>A linear filter at exactly half size averages each 2 x 2 block: a box filter that skips no pixel.</summary>
    private static readonly SKSamplingOptions HalvingSampling = new(SKFilterMode.Linear, SKMipmapMode.None);

    /// <summary>Mitchell cubic for the last step, a factor below two: smooth gradients and crisp edges.</summary>
    private static readonly SKSamplingOptions FinalSampling = new(SKCubicResampler.Mitchell);

    public async Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        // Skia reads the header to pick a decoder, then rewinds to decode, so it needs a seekable stream. Uploaded
        // form files and opened files are seekable; anything else is copied to memory first (the Application layer
        // caps uploads at 20 MB).
        if (source.CanSeek)
        {
            return Process(source, cancellationToken);
        }

        using var buffered = new MemoryStream();
        await source.CopyToAsync(buffered, cancellationToken);
        buffered.Position = 0;

        return Process(buffered, cancellationToken);
    }

    private static ProcessedImage Process(Stream source, CancellationToken cancellationToken)
    {
        using var codec = CreateCodec(source);
        RejectOversized(codec.Info);

        using var decoded = Decode(codec);

        // Orientation first. Phone cameras store the sensor image as shot plus an EXIF flag that says how to rotate
        // it for display. Rotating the pixels themselves keeps the photo upright after the flag is gone with the
        // rest of the metadata. Most files carry no flag and are used as decoded.
        using var oriented = codec.EncodedOrigin == SKEncodedOrigin.TopLeft ? null : Orient(decoded, codec.EncodedOrigin);
        var upright = oriented ?? decoded;

        cancellationToken.ThrowIfCancellationRequested();
        var dominantColorHex = AverageColorHex(upright);
        var variants = new List<ProcessedVariant>(MediaVariants.All.Count);

        try
        {
            foreach (var variant in MediaVariants.All)
            {
                cancellationToken.ThrowIfCancellationRequested();
                variants.Add(EncodeVariant(upright, variant));
            }
        }
        catch
        {
            // Streams already produced would leak if a later variant failed.
            foreach (var produced in variants)
            {
                produced.Content.Dispose();
            }

            throw;
        }

        var largest = variants.MaxBy(variant => variant.Width * variant.Height)!;

        return new ProcessedImage(
            largest.Width,
            largest.Height,
            variants.Sum(variant => variant.Content.Length),
            dominantColorHex,
            variants);
    }

    /// <summary>
    /// Opens a decoder on the stream without taking the stream over: the caller still owns and disposes it.
    /// Bytes that no Skia codec recognises are the Application's "not an image".
    /// </summary>
    private static SKCodec CreateCodec(Stream source)
    {
        using var skiaStream = new SKManagedStream(source, disposeManagedStream: false);
        var codec = SKCodec.Create(skiaStream, out var result);

        return codec
            ?? throw new InvalidImageException($"The stream is not a JPEG, PNG or WebP image that can be decoded (Skia: {result}).");
    }

    private static void RejectOversized(SKImageInfo info)
    {
        if ((long)info.Width * info.Height > MaxPixels)
        {
            throw new InvalidImageException(string.Create(
                CultureInfo.InvariantCulture,
                $"The image is {info.Width} x {info.Height} pixels; images above {MaxPixels / 1_000_000} megapixels are not accepted."));
        }
    }

    /// <summary>
    /// Decodes into 8-bit RGBA in sRGB. Asking the codec for an sRGB destination makes it convert from the file's
    /// embedded profile while decoding (Display P3 on recent phones), so colours survive even though the variants
    /// carry no profile of their own. Alpha stays opaque for opaque sources; otherwise it is premultiplied, Skia's
    /// native working format. A partial decode (truncated upload) is rejected rather than stored half grey, because
    /// the original is discarded afterwards and nothing could repair it.
    /// </summary>
    private static SKBitmap Decode(SKCodec codec)
    {
        using var srgb = SKColorSpace.CreateSrgb();
        var info = new SKImageInfo(
            codec.Info.Width,
            codec.Info.Height,
            SKColorType.Rgba8888,
            codec.Info.IsOpaque ? SKAlphaType.Opaque : SKAlphaType.Premul,
            srgb);

        var bitmap = new SKBitmap(info);

        try
        {
            var result = codec.GetPixels(info, bitmap.GetPixels());

            if (result != SKCodecResult.Success)
            {
                throw new InvalidImageException($"The image data could not be decoded (Skia: {result}).");
            }
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }

        return bitmap;
    }

    /// <summary>
    /// Rotates and mirrors the decoded pixels so the picture displays upright without its EXIF flag. The flag
    /// (EXIF tag 0x0112, values 1 to 8, surfaced by Skia as <see cref="SKEncodedOrigin"/>) names where the first
    /// stored row and column appear on screen. Every value is "rotate clockwise by a multiple of 90 degrees, then
    /// mirror left to right or not", which is the table below. Values 5 to 8 swap width and height.
    /// </summary>
    internal static SKBitmap Orient(SKBitmap source, SKEncodedOrigin origin)
    {
        var (rotation, mirror) = origin switch
        {
            SKEncodedOrigin.TopLeft => (0, false), // 1: stored upright
            SKEncodedOrigin.TopRight => (0, true), // 2: mirrored
            SKEncodedOrigin.BottomRight => (180, false), // 3: upside down
            SKEncodedOrigin.BottomLeft => (180, true), // 4: upside down and mirrored, in effect a vertical flip
            SKEncodedOrigin.LeftTop => (90, true), // 5: transposed
            SKEncodedOrigin.RightTop => (90, false), // 6: the common one, a phone held upright storing the sensor sideways
            SKEncodedOrigin.RightBottom => (270, true), // 7: transversed
            SKEncodedOrigin.LeftBottom => (270, false), // 8: a phone held upright the other way round
            _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, "Unknown EXIF orientation."),
        };

        var swapsAxes = rotation is 90 or 270;
        var width = swapsAxes ? source.Height : source.Width;
        var height = swapsAxes ? source.Width : source.Height;
        var upright = new SKBitmap(source.Info.WithSize(width, height));

        try
        {
            using var canvas = new SKCanvas(upright);

            // Canvas transforms compose so that the one issued last touches the pixels first, so read bottom-up:
            // rotate about the origin, translate the result back into view, then mirror across the vertical axis.
            if (mirror)
            {
                canvas.Translate(width, 0);
                canvas.Scale(-1, 1);
            }

            switch (rotation)
            {
                case 90:
                    canvas.Translate(width, 0);
                    break;
                case 180:
                    canvas.Translate(width, height);
                    break;
                case 270:
                    canvas.Translate(0, height);
                    break;
            }

            canvas.RotateDegrees(rotation);

            // Right-angle rotations map pixel centres onto pixel centres, so nearest sampling copies them exactly.
            using var image = SKImage.FromBitmap(source);
            canvas.DrawImage(image, 0, 0);
        }
        catch
        {
            upright.Dispose();
            throw;
        }

        return upright;
    }

    /// <summary>
    /// Resizes so the long edge is the variant's target, keeping the aspect ratio, and encodes to WebP.
    /// The source is never upscaled: a 1600 px photo yields a 1600 px "large" variant, because enlarging adds
    /// bytes but no detail.
    /// </summary>
    private static ProcessedVariant EncodeVariant(SKBitmap upright, MediaVariant variant)
    {
        var target = variant.LongEdgePixels();

        if (Math.Max(upright.Width, upright.Height) <= target)
        {
            return Encode(upright, variant);
        }

        var (width, height) = upright.Width >= upright.Height
            ? (target, ScaleEdge(upright.Height, upright.Width, target))
            : (ScaleEdge(upright.Width, upright.Height, target), target);

        using var resized = Resize(upright, width, height);
        return Encode(resized, variant);
    }

    /// <summary>The short edge once the long edge is <paramref name="target"/>, rounded, never below one pixel.</summary>
    private static int ScaleEdge(int shortEdge, int longEdge, int target) =>
        Math.Max(1, (int)Math.Round(shortEdge * (double)target / longEdge));

    /// <summary>
    /// Shrinks in steps. While the picture is more than twice the target it is halved with a linear filter, which
    /// at half size averages every 2 x 2 block, so no source pixel is skipped and fine texture cannot alias into
    /// moire. The last step, a factor below two, is a Mitchell cubic resample that keeps edges crisp. A single cubic
    /// pass would weigh only 4 x 4 source pixels per output pixel, far too few for a 6000 px phone photo becoming a
    /// 400 px thumbnail.
    /// </summary>
    private static SKBitmap Resize(SKBitmap source, int width, int height)
    {
        SKBitmap? halved = null;

        try
        {
            var current = source;

            while (current.Width > 2 * width && current.Height > 2 * height)
            {
                var next = ResizeOnce(current, current.Width / 2, current.Height / 2, HalvingSampling);
                halved?.Dispose();
                halved = next;
                current = next;
            }

            return ResizeOnce(current, width, height, FinalSampling);
        }
        finally
        {
            halved?.Dispose();
        }
    }

    private static SKBitmap ResizeOnce(SKBitmap source, int width, int height, SKSamplingOptions sampling) =>
        source.Resize(source.Info.WithSize(width, height), sampling)
        ?? throw new InvalidOperationException(string.Create(
            CultureInfo.InvariantCulture,
            $"Skia could not resize the image to {width} x {height} pixels."));

    /// <summary>
    /// Encodes to an in-memory WebP stream positioned at the start, ready for <see cref="IMediaStorage"/>. The pixels
    /// go to the encoder untagged: they are sRGB, which is what browsers assume for an untagged image, so no ICC
    /// profile is written. Skia's WebP encoder emits nothing but the bitstream, so the file has no EXIF, XMP or
    /// IPTC chunk either; the test walks the RIFF chunks to prove it.
    /// </summary>
    private static ProcessedVariant Encode(SKBitmap bitmap, MediaVariant variant)
    {
        var content = new MemoryStream();

        try
        {
            using var pixels = new SKPixmap(bitmap.Info.WithColorSpace(null), bitmap.GetPixels(), bitmap.RowBytes);
            using var target = new SKManagedWStream(content, disposeManagedStream: false);

            if (!pixels.Encode(target, WebpOptions))
            {
                throw new InvalidOperationException($"Skia could not encode the {variant.Name()} variant as WebP.");
            }
        }
        catch
        {
            content.Dispose();
            throw;
        }

        content.Position = 0;
        return new ProcessedVariant(variant, content, bitmap.Width, bitmap.Height);
    }

    /// <summary>
    /// The average colour of the whole picture, shown as a placeholder while the real image loads. The picture is
    /// shrunk to a small swatch with the same filters as the variants, so every source pixel contributes, and the
    /// swatch is averaged into <c>#RRGGBB</c>.
    /// </summary>
    private static string AverageColorHex(SKBitmap upright)
    {
        using var swatch = Resize(upright, SwatchSize, SwatchSize);
        var pixels = swatch.Pixels;
        var red = 0L;
        var green = 0L;
        var blue = 0L;

        foreach (var pixel in pixels)
        {
            red += pixel.Red;
            green += pixel.Green;
            blue += pixel.Blue;
        }

        var count = pixels.Length;
        return string.Create(CultureInfo.InvariantCulture, $"#{red / count:X2}{green / count:X2}{blue / count:X2}");
    }
}
