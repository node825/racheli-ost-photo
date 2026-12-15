namespace RacheliOstPhoto.MediaImport.Tests;

/// <summary>Where the real repository files are, found from the test binaries the same way the tool finds them from the shell.</summary>
internal static class RepositoryPaths
{
    public static string Root { get; } =
        RepositoryRoot.Locate(AppContext.BaseDirectory)
        ?? throw new InvalidOperationException($"No repository root found above {AppContext.BaseDirectory}.");

    public static string SeedFolder => Path.Combine(Root, "seed");

    public static string MapFile => Path.Combine(SeedFolder, "media-import-map.json");

    public static string ExifFixture => Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-with-exif.jpg");
}
