namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// Finds the repository root so relative defaults (mapping file, media folder, database) mean the same thing whether
/// the tool runs through <c>npm run import:media</c> at the root or through <c>dotnet run</c> inside the project.
/// The root is the nearest ancestor holding both <c>package.json</c> and a <c>seed</c> folder.
/// </summary>
public static class RepositoryRoot
{
    public static string? Locate(string startDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startDirectory);

        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "package.json"))
                && Directory.Exists(Path.Combine(directory.FullName, "seed")))
            {
                return directory.FullName;
            }
        }

        return null;
    }
}
