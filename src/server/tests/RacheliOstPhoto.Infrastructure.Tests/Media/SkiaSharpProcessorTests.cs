using System.Buffers.Binary;
using System.Text;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Infrastructure.Media;
using SkiaSharp;

namespace RacheliOstPhoto.Infrastructure.Tests.Media;

/// <summary>
/// Runs the real processor over a committed JPEG: 1600 x 1000 px of colour tiles carrying EXIF orientation 6
/// (rotate 90 degrees clockwise to view), camera and GPS tags and an XMP packet. Viewed correctly the picture is
/// portrait, 1000 x 1600, which is what every variant must come out as. The metadata checks read the file formats
/// themselves (JPEG APP1 segment in, WebP RIFF chunks out) so they do not depend on what any imaging library reports.
/// </summary>
public class SkiaSharpProcessorTests
{
    private const int UprightWidth = 1000;
    private const int UprightHeight = 1600;

    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-with-exif.jpg");

    [Fact]
    public async Task Fixture_CarriesTheMetadataTheProcessorMustRemove()
    {
        var jpeg = await File.ReadAllBytesAsync(FixturePath, CancellationToken.None);

        var (orientation, hasGpsIfd) = ReadExif(jpeg);

        Assert.Equal((ushort)6, orientation);
        Assert.True(hasGpsIfd, "The fixture should carry a GPS IFD.");
        Assert.True(jpeg.AsSpan().IndexOf("http://ns.adobe.com/xap/1.0/"u8) >= 0, "The fixture should carry an XMP packet.");
    }

    [Fact]
    public async Task Process_RotatedJpeg_ProducesThreeUprightVariantsWithoutUpscaling()
    {
        var processed = await ProcessFixtureAsync();

        try
        {
            Assert.Equal(MediaVariants.All, processed.Variants.Select(variant => variant.Variant).ToList());

            // Long edges 400 and 1200; the "large" target of 2000 exceeds the source, so it keeps 1600.
            Assert.Equal(400, VariantOf(processed, MediaVariant.Thumb).Height);
            Assert.Equal(1200, VariantOf(processed, MediaVariant.Medium).Height);
            Assert.Equal(UprightHeight, VariantOf(processed, MediaVariant.Large).Height);
            Assert.Equal(UprightWidth, VariantOf(processed, MediaVariant.Large).Width);

            foreach (var variant in processed.Variants)
            {
                Assert.True(variant.Height > variant.Width, $"{variant.Variant} should be portrait after orientation.");
                AssertAspectRatioPreserved(variant);
            }
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    /// <summary>
    /// A 3 x 2 picture of six distinct colours, laid out as "ABC/DEF", through every EXIF orientation. The expected
    /// layouts are what a viewer shows for each flag value, row by row.
    /// </summary>
    [Theory]
    [InlineData(SKEncodedOrigin.TopLeft, "ABC/DEF")]
    [InlineData(SKEncodedOrigin.TopRight, "CBA/FED")]
    [InlineData(SKEncodedOrigin.BottomRight, "FED/CBA")]
    [InlineData(SKEncodedOrigin.BottomLeft, "DEF/ABC")]
    [InlineData(SKEncodedOrigin.LeftTop, "AD/BE/CF")]
    [InlineData(SKEncodedOrigin.RightTop, "DA/EB/FC")]
    [InlineData(SKEncodedOrigin.RightBottom, "FC/EB/DA")]
    [InlineData(SKEncodedOrigin.LeftBottom, "CF/BE/AD")]
    public void Orient_EveryExifOrientation_MovesEachPixelToItsDisplayedPlace(SKEncodedOrigin origin, string expectedLayout)
    {
        using var source = new SKBitmap(3, 2);
        source.SetPixel(0, 0, TileColour('A'));
        source.SetPixel(1, 0, TileColour('B'));
        source.SetPixel(2, 0, TileColour('C'));
        source.SetPixel(0, 1, TileColour('D'));
        source.SetPixel(1, 1, TileColour('E'));
        source.SetPixel(2, 1, TileColour('F'));

        using var oriented = SkiaSharpProcessor.Orient(source, origin);

        Assert.Equal(expectedLayout, Layout(oriented));
    }

    [Fact]
    public async Task Process_Variants_AreWebpStreamsPositionedAtTheStart()
    {
        var processed = await ProcessFixtureAsync();

        try
        {
            foreach (var variant in processed.Variants)
            {
                Assert.Equal(0, variant.Content.Position);

                var header = new byte[ImageSignatures.HeaderLength];
                variant.Content.ReadExactly(header);
                variant.Content.Position = 0;

                Assert.Equal(ImageSignatures.WebP, ImageSignatures.Detect(header));
            }
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    [Fact]
    public async Task Process_Variants_CarryNoExifAndNoXmp()
    {
        var processed = await ProcessFixtureAsync();

        try
        {
            foreach (var variant in processed.Variants)
            {
                var bytes = ReadAll(variant.Content);
                var chunks = RiffChunkIds(bytes);

                // The walker really saw the container: a WebP always has its bitstream chunk.
                Assert.Contains(chunks, id => id is "VP8 " or "VP8L" or "VP8X");
                Assert.DoesNotContain("EXIF", chunks);
                Assert.DoesNotContain("XMP ", chunks);

                using var decoded = SKBitmap.Decode(bytes);
                Assert.NotNull(decoded);
                Assert.Equal(variant.Width, decoded.Width);
                Assert.Equal(variant.Height, decoded.Height);
            }
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    [Fact]
    public async Task Process_ReportsTheLargestVariantAndTheTotalBytes()
    {
        var processed = await ProcessFixtureAsync();

        try
        {
            var large = VariantOf(processed, MediaVariant.Large);

            Assert.Equal(large.Width, processed.Width);
            Assert.Equal(large.Height, processed.Height);
            Assert.Equal(processed.Variants.Sum(variant => variant.Content.Length), processed.SizeBytes);
            Assert.True(processed.SizeBytes > 0);
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    [Fact]
    public async Task Process_DominantColor_IsAnUpperCaseHexColour()
    {
        var processed = await ProcessFixtureAsync();

        try
        {
            Assert.Matches("^#[0-9A-F]{6}$", processed.DominantColorHex);
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    [Fact]
    public async Task Process_SmallPng_KeepsItsSizeInEveryVariant()
    {
        using var source = new MemoryStream();
        using (var bitmap = new SKBitmap(300, 200))
        {
            bitmap.Erase(new SKColor(201, 76, 115));
            using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            png.SaveTo(source);
        }

        source.Position = 0;
        var processed = await new SkiaSharpProcessor().ProcessAsync(source, CancellationToken.None);

        try
        {
            Assert.Equal(3, processed.Variants.Count);
            Assert.All(processed.Variants, variant =>
            {
                Assert.Equal(300, variant.Width);
                Assert.Equal(200, variant.Height);
            });
            Assert.Equal(300, processed.Width);
            Assert.Equal(200, processed.Height);

            // A flat picture averages to its own colour; resampling may move a channel by a step.
            Assert.StartsWith("#C", processed.DominantColorHex, StringComparison.Ordinal);
        }
        finally
        {
            await DisposeVariantsAsync(processed);
        }
    }

    [Fact]
    public async Task Process_RandomBytes_ThrowsInvalidImageAndLeavesTheStreamOpen()
    {
        var bytes = new byte[4096];
        Random.Shared.NextBytes(bytes);
        bytes[0] = 0x00; // make sure the first bytes cannot pass for any known signature
        using var source = new MemoryStream(bytes);

        await Assert.ThrowsAsync<InvalidImageException>(
            () => new SkiaSharpProcessor().ProcessAsync(source, CancellationToken.None));

        // The caller owns the stream; the processor must not dispose it on the way out.
        Assert.True(source.CanRead);
    }

    [Fact]
    public async Task Process_TruncatedJpeg_ThrowsInvalidImage()
    {
        // Half the fixture: the header is intact, the scan data stops early. Storing a half-grey photo whose original
        // is then discarded would be worse than rejecting the upload.
        var jpeg = await File.ReadAllBytesAsync(FixturePath, CancellationToken.None);
        using var source = new MemoryStream(jpeg, 0, jpeg.Length / 2);

        await Assert.ThrowsAsync<InvalidImageException>(
            () => new SkiaSharpProcessor().ProcessAsync(source, CancellationToken.None));
    }

    [Fact]
    public async Task Process_HeaderDeclaringHundredsOfMegapixels_IsRejectedBeforeDecoding()
    {
        // A JPEG header (SOI, SOF0, SOS) declaring 20000 x 20000 pixels and no scan data: 1.6 GB if decoded.
        byte[] header =
        [
            0xFF, 0xD8,
            0xFF, 0xC0, 0x00, 0x11, 0x08, 0x4E, 0x20, 0x4E, 0x20, 0x03, 0x01, 0x22, 0x00, 0x02, 0x11, 0x01, 0x03, 0x11, 0x01,
            0xFF, 0xDA, 0x00, 0x0C, 0x03, 0x01, 0x00, 0x02, 0x11, 0x03, 0x11, 0x00, 0x3F, 0x00,
        ];
        using var source = new MemoryStream(header);

        var exception = await Assert.ThrowsAsync<InvalidImageException>(
            () => new SkiaSharpProcessor().ProcessAsync(source, CancellationToken.None));

        Assert.Contains("megapixels", exception.Message, StringComparison.Ordinal);
    }

    private static async Task<ProcessedImage> ProcessFixtureAsync()
    {
        await using var source = File.OpenRead(FixturePath);
        return await new SkiaSharpProcessor().ProcessAsync(source, CancellationToken.None);
    }

    private static ProcessedVariant VariantOf(ProcessedImage processed, MediaVariant variant) =>
        processed.Variants.Single(candidate => candidate.Variant == variant);

    /// <summary>Width follows from height at the source ratio of 1000:1600, allowing one pixel of rounding.</summary>
    private static void AssertAspectRatioPreserved(ProcessedVariant variant)
    {
        var expectedWidth = (int)Math.Round(variant.Height * (double)UprightWidth / UprightHeight);
        Assert.InRange(variant.Width, expectedWidth - 1, expectedWidth + 1);
    }

    private static async Task DisposeVariantsAsync(ProcessedImage processed)
    {
        foreach (var variant in processed.Variants)
        {
            await variant.Content.DisposeAsync();
        }
    }

    /// <summary>
    /// A minimal EXIF reader: finds the <c>Exif\0\0</c> header of the APP1 segment, reads the TIFF byte order and
    /// walks IFD0 for the Orientation tag (0x0112) and the GPS IFD pointer (0x8825).
    /// </summary>
    private static (ushort? Orientation, bool HasGpsIfd) ReadExif(byte[] jpeg)
    {
        var header = "Exif\0\0"u8;
        var start = jpeg.AsSpan().IndexOf(header);

        if (start < 0)
        {
            return (null, false);
        }

        var tiff = start + header.Length;
        var littleEndian = jpeg[tiff] == (byte)'I';

        ushort ReadUInt16(int offset) => littleEndian
            ? BinaryPrimitives.ReadUInt16LittleEndian(jpeg.AsSpan(offset))
            : BinaryPrimitives.ReadUInt16BigEndian(jpeg.AsSpan(offset));

        uint ReadUInt32(int offset) => littleEndian
            ? BinaryPrimitives.ReadUInt32LittleEndian(jpeg.AsSpan(offset))
            : BinaryPrimitives.ReadUInt32BigEndian(jpeg.AsSpan(offset));

        var ifd0 = tiff + (int)ReadUInt32(tiff + 4);
        var entryCount = ReadUInt16(ifd0);
        ushort? orientation = null;
        var hasGpsIfd = false;

        for (var index = 0; index < entryCount; index++)
        {
            var entry = ifd0 + 2 + (index * 12); // tag (2), type (2), count (4), value or offset (4)

            switch (ReadUInt16(entry))
            {
                case 0x0112:
                    orientation = ReadUInt16(entry + 8); // a SHORT sits left-aligned in the value field
                    break;
                case 0x8825:
                    hasGpsIfd = true;
                    break;
            }
        }

        return (orientation, hasGpsIfd);
    }

    /// <summary>The four-character ids of the chunks in a WebP (RIFF) container, in file order.</summary>
    private static List<string> RiffChunkIds(byte[] webp)
    {
        Assert.Equal("RIFF", Encoding.ASCII.GetString(webp, 0, 4));
        Assert.Equal("WEBP", Encoding.ASCII.GetString(webp, 8, 4));

        var ids = new List<string>();
        var offset = 12; // past "RIFF", the file size and "WEBP"

        while (offset + 8 <= webp.Length)
        {
            ids.Add(Encoding.ASCII.GetString(webp, offset, 4));
            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(webp.AsSpan(offset + 4));
            offset += 8 + size + (size & 1); // header, payload, padding to an even length
        }

        return ids;
    }

    private static byte[] ReadAll(Stream stream)
    {
        stream.Position = 0;
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        stream.Position = 0;
        return copy.ToArray();
    }

    private static SKColor TileColour(char tile) =>
        tile switch
        {
            'A' => new SKColor(255, 0, 0),
            'B' => new SKColor(0, 255, 0),
            'C' => new SKColor(0, 0, 255),
            'D' => new SKColor(255, 255, 0),
            'E' => new SKColor(255, 0, 255),
            'F' => new SKColor(0, 255, 255),
            _ => throw new ArgumentOutOfRangeException(nameof(tile), tile, "Unknown tile."),
        };

    /// <summary>Rows of tile letters separated by slashes, read back from the bitmap; "?" marks an unexpected colour.</summary>
    private static string Layout(SKBitmap bitmap)
    {
        var rows = new List<string>(bitmap.Height);

        for (var y = 0; y < bitmap.Height; y++)
        {
            var row = new StringBuilder(bitmap.Width);

            for (var x = 0; x < bitmap.Width; x++)
            {
                var colour = bitmap.GetPixel(x, y);
                var tile = "ABCDEF".FirstOrDefault(candidate => TileColour(candidate) == colour, '?');
                row.Append(tile);
            }

            rows.Add(row.ToString());
        }

        return string.Join('/', rows);
    }
}
