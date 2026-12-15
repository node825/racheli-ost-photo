using RacheliOstPhoto.Infrastructure.Options;

namespace RacheliOstPhoto.Infrastructure.Media;

/// <summary>Resolves the media root folder from <see cref="MediaOptions"/>.</summary>
public static class MediaPaths
{
    public static string ResolveRoot(MediaOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return Path.GetFullPath(options.RootPath, Directory.GetCurrentDirectory());
    }

    /// <summary>Creates the root folder if it is missing and returns its full path.</summary>
    public static string EnsureRoot(MediaOptions options)
    {
        var root = ResolveRoot(options);
        Directory.CreateDirectory(root);
        return root;
    }
}
