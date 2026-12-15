namespace RacheliOstPhoto.Application.Common.Media;

/// <summary>
/// Recognises the three accepted upload formats by their leading bytes and holds the upload limits.
/// Pure: the caller reads the bytes, this class only interprets them, so it is trivially testable.
/// </summary>
public static class ImageSignatures
{
    public const string Jpeg = "image/jpeg";
    public const string Png = "image/png";
    public const string WebP = "image/webp";

    /// <summary>20 MB per file.</summary>
    public const long MaxFileSizeBytes = 20L * 1024 * 1024;

    public const int MaxFilesPerUpload = 10;

    /// <summary>How many leading bytes <see cref="Detect"/> needs; the WebP signature is the longest at 12.</summary>
    public const int HeaderLength = 12;

    public static readonly IReadOnlySet<string> AllowedContentTypes =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { Jpeg, Png, WebP };

    // Signatures as the files really start, independent of the name or content type the browser reports.
    private static ReadOnlySpan<byte> JpegSignature => [0xFF, 0xD8, 0xFF];

    private static ReadOnlySpan<byte> PngSignature => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    // WebP is a RIFF container: "RIFF", four bytes of file size, then "WEBP".
    private static ReadOnlySpan<byte> RiffSignature => "RIFF"u8;

    private static ReadOnlySpan<byte> WebPSignature => "WEBP"u8;

    /// <summary>The content type the bytes really are, or null when they are not a JPEG, PNG or WebP file.</summary>
    public static string? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(JpegSignature))
        {
            return Jpeg;
        }

        if (header.StartsWith(PngSignature))
        {
            return Png;
        }

        if (header.Length >= HeaderLength
            && header[..4].SequenceEqual(RiffSignature)
            && header[8..12].SequenceEqual(WebPSignature))
        {
            return WebP;
        }

        return null;
    }

    public static bool IsAllowedContentType(string? contentType) =>
        contentType is not null && AllowedContentTypes.Contains(contentType);

    /// <summary>
    /// True when the bytes are a supported image and agree with the content type the client declared.
    /// A renamed executable or a PNG sent as <c>image/jpeg</c> both fail here, before any decoder sees them.
    /// </summary>
    public static bool Matches(ReadOnlySpan<byte> header, string? declaredContentType)
    {
        var detected = Detect(header);
        return detected is not null && string.Equals(detected, declaredContentType, StringComparison.OrdinalIgnoreCase);
    }
}
