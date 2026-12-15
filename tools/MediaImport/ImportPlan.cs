using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Application.Photos;

namespace RacheliOstPhoto.MediaImport;

/// <summary>One file the import will process, with everything that can be decided before touching the database.</summary>
/// <param name="Path">Absolute path of the original.</param>
/// <param name="FileName">The name as it is in the source folder.</param>
/// <param name="Slug">Target category slug from the prefix map.</param>
/// <param name="KeptFileName">The name to store on the Photo row, or null when it must be discarded (could name a child).</param>
/// <param name="SortOrder">The number in the file name, or null when the photo is appended to its category.</param>
public sealed record PlannedFile(string Path, string FileName, string Slug, string? KeptFileName, int? SortOrder);

/// <summary>A file the run will not import, and why, in words the owner can act on.</summary>
public sealed record SkippedFile(string FileName, string Reason);

/// <summary>
/// The plan for one source folder: which files are real images and where they go. Built before anything is
/// written, so <c>--dry-run</c> can print it, and a file whose leading bytes are not an image is rejected here,
/// before any decoder sees it (the same check admin upload applies). Files with other extensions are ignored
/// quietly; a Drive export has its share of <c>desktop.ini</c> and sidecar files.
/// </summary>
public sealed class ImportPlan
{
    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private ImportPlan(string sourceFolder, IReadOnlyList<PlannedFile> files, IReadOnlyList<SkippedFile> skipped, int ignoredCount)
    {
        SourceFolder = sourceFolder;
        Files = files;
        Skipped = skipped;
        IgnoredCount = ignoredCount;
    }

    public string SourceFolder { get; }

    public IReadOnlyList<PlannedFile> Files { get; }

    public IReadOnlyList<SkippedFile> Skipped { get; }

    /// <summary>Files with a non-image extension; listed as a count only.</summary>
    public int IgnoredCount { get; }

    /// <summary>Scans the top level of <paramref name="sourceFolder"/> in name order.</summary>
    public static ImportPlan Build(string sourceFolder, PrefixMap prefixMap)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceFolder);
        ArgumentNullException.ThrowIfNull(prefixMap);

        var files = new List<PlannedFile>();
        var skipped = new List<SkippedFile>();
        var ignored = 0;

        var paths = Directory.EnumerateFiles(sourceFolder, "*", SearchOption.TopDirectoryOnly)
            .OrderBy(path => System.IO.Path.GetFileName(path), StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths)
        {
            var fileName = System.IO.Path.GetFileName(path);

            if (!ImageExtensions.Contains(System.IO.Path.GetExtension(fileName)))
            {
                ignored++;
                continue;
            }

            var detected = DetectImageType(path);
            if (detected is null)
            {
                skipped.Add(new SkippedFile(fileName, "not a JPEG, PNG or WebP file (the leading bytes do not match any image signature)"));
                continue;
            }

            // A numbered category file keeps its name; anything else must pass the upload
            // policy, which keeps only machine-looking names, so a file named after a child is never stored.
            var keptFileName = prefixMap.IsNumberedCategoryFile(fileName) ? fileName : OriginalFileNamePolicy.Keep(fileName);

            files.Add(new PlannedFile(
                path,
                fileName,
                prefixMap.Resolve(fileName),
                keptFileName,
                FileNameSortOrder.TryGet(fileName)));
        }

        return new ImportPlan(sourceFolder, files, skipped, ignored);
    }

    private static string? DetectImageType(string path)
    {
        var header = new byte[ImageSignatures.HeaderLength];

        using var stream = File.OpenRead(path);
        var read = stream.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);

        return ImageSignatures.Detect(header.AsSpan(0, read));
    }
}
