using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>
/// Turns an uploaded or imported image into the three WebP variants with all metadata stripped, and measures it.
/// Implemented with SkiaSharp in Infrastructure; admin upload and the import tool share it.
/// </summary>
public interface IImageProcessor
{
    Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken);
}

/// <summary>One produced variant. The caller owns and disposes the stream after storing it.</summary>
public sealed record ProcessedVariant(MediaVariant Variant, Stream Content, int Width, int Height);

/// <summary>The result of processing: dimensions of the largest variant, total bytes, dominant colour and the variants.</summary>
public sealed record ProcessedImage(
    int Width,
    int Height,
    long SizeBytes,
    string DominantColorHex,
    IReadOnlyList<ProcessedVariant> Variants);
