namespace RacheliOstPhoto.Application.Common.Media;

/// <summary>The three sizes every photo is stored in. Originals are never kept.</summary>
public enum MediaVariant
{
    /// <summary>400 px on the long edge.</summary>
    Thumb,

    /// <summary>1200 px on the long edge.</summary>
    Medium,

    /// <summary>2000 px on the long edge.</summary>
    Large,
}

public static class MediaVariants
{
    public static readonly IReadOnlyList<MediaVariant> All = [MediaVariant.Thumb, MediaVariant.Medium, MediaVariant.Large];

    /// <summary>The URL and folder segment: <c>thumb</c>, <c>medium</c>, <c>large</c>.</summary>
    public static string Name(this MediaVariant variant) =>
        variant switch
        {
            MediaVariant.Thumb => "thumb",
            MediaVariant.Medium => "medium",
            MediaVariant.Large => "large",
            _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, "Unknown media variant."),
        };

    public static int LongEdgePixels(this MediaVariant variant) =>
        variant switch
        {
            MediaVariant.Thumb => 400,
            MediaVariant.Medium => 1200,
            MediaVariant.Large => 2000,
            _ => throw new ArgumentOutOfRangeException(nameof(variant), variant, "Unknown media variant."),
        };

    public static bool TryParse(string? name, out MediaVariant variant)
    {
        switch (name?.ToLowerInvariant())
        {
            case "thumb":
                variant = MediaVariant.Thumb;
                return true;
            case "medium":
                variant = MediaVariant.Medium;
                return true;
            case "large":
                variant = MediaVariant.Large;
                return true;
            default:
                variant = default;
                return false;
        }
    }
}

/// <summary>Relative URLs of the three variants, ready for <c>srcset</c>. The client prefixes the API origin.</summary>
public sealed record PhotoUrls(string Thumb, string Medium, string Large)
{
    public static PhotoUrls For(Guid storageKey) =>
        new(UrlFor(MediaVariant.Thumb, storageKey), UrlFor(MediaVariant.Medium, storageKey), UrlFor(MediaVariant.Large, storageKey));

    public static string UrlFor(MediaVariant variant, Guid storageKey) => $"/media/{variant.Name()}/{storageKey}.webp";
}
