namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// Hand-written parsing of the few options the tool has; a parsing package would be more code than this.
/// Supports <c>--name value</c> and <c>--name=value</c>, a bare first argument as the source folder (the form the
/// spec shows: <c>npm run import:media -- &lt;folder&gt;</c>) and the usual help switches.
/// </summary>
public static class ArgumentParser
{
    public const string DefaultMapFile = "seed/media-import-map.json";
    public const string DefaultMediaRoot = "src/server/RacheliOstPhoto.Api/media";
    public const string DefaultDatabaseFile = "src/server/RacheliOstPhoto.Api/app.db";

    public static string Usage =>
        """
        RacheliOstPhoto media import: turns a folder of originals into three WebP variants per image and
        unpublished Photo rows. Originals are never copied; metadata is stripped.

        Usage:
          npm run import:media -- --source <folder> [options]
          npm run import:media -- <folder> [options]

        Options:
          --source <folder>       Folder with the original JPG/PNG/WebP files (top level only). Required.
          --map <file>            Prefix-to-slug mapping. Default: seed/media-import-map.json
          --media-root <folder>   Where {variant}/{storageKey}.webp are written. Default: src/server/RacheliOstPhoto.Api/media
          --connection <string>   SQLite connection string. Default: Data Source=src/server/RacheliOstPhoto.Api/app.db
          --dry-run               Print the plan (file, slug, kept name, sort order) and write nothing.
          --help                  Show this text.

        Relative paths resolve from the repository root (the folder holding package.json and seed/).
        Exit codes: 0 success, 1 usage or fatal error, 2 finished but some files were skipped.
        """;

    /// <summary>Parses <paramref name="args"/>; relative paths and the defaults resolve against <paramref name="baseDirectory"/>.</summary>
    public static ParsedCommandLine Parse(IReadOnlyList<string> args, string baseDirectory)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDirectory);

        string? source = null;
        string? map = null;
        string? mediaRoot = null;
        string? connection = null;
        var dryRun = false;

        for (var index = 0; index < args.Count; index++)
        {
            var argument = args[index];

            if (argument is "--help" or "-h" or "-?" or "/?")
            {
                return ParsedCommandLine.Help;
            }

            if (argument == "--dry-run")
            {
                dryRun = true;
                continue;
            }

            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                if (source is not null)
                {
                    return ParsedCommandLine.Fail($"Unexpected argument '{argument}'. The source folder was already given.");
                }

                source = argument;
                continue;
            }

            // --name=value or --name value; both are common on the two shells this runs from.
            var name = argument;
            string? value = null;
            var equals = argument.IndexOf('=', StringComparison.Ordinal);

            if (equals > 0)
            {
                name = argument[..equals];
                value = argument[(equals + 1)..];
            }
            else if (index + 1 < args.Count)
            {
                value = args[++index];
            }

            if (string.IsNullOrWhiteSpace(value))
            {
                return ParsedCommandLine.Fail($"Option '{name}' needs a value.");
            }

            switch (name)
            {
                case "--source":
                    source = value;
                    break;
                case "--map":
                    map = value;
                    break;
                case "--media-root":
                    mediaRoot = value;
                    break;
                case "--connection":
                    connection = value;
                    break;
                default:
                    return ParsedCommandLine.Fail($"Unknown option '{name}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(source))
        {
            return ParsedCommandLine.Fail("The source folder is required: --source <folder>.");
        }

        var databasePath = Path.GetFullPath(DefaultDatabaseFile, baseDirectory);

        return ParsedCommandLine.Ok(new ImportArguments(
            Path.GetFullPath(source, baseDirectory),
            Path.GetFullPath(map ?? DefaultMapFile, baseDirectory),
            Path.GetFullPath(mediaRoot ?? DefaultMediaRoot, baseDirectory),
            connection ?? $"Data Source={databasePath}",
            dryRun));
    }
}
