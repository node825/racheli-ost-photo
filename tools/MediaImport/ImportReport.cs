namespace RacheliOstPhoto.MediaImport;

/// <summary>One photo that made it into the database, with what the report and the tests need to find it again.</summary>
public sealed record ImportedFile(string FileName, string Slug, Guid StorageKey, int SortOrder, long BytesWritten);

/// <summary>
/// The outcome of one run, returned by <see cref="ImportService"/> and rendered by <c>ReportPrinter</c>. Holding the
/// facts in an object rather than printing as we go keeps the service testable and the console format replaceable.
/// </summary>
public sealed class ImportReport
{
    public ImportReport(
        string sourceFolder,
        IReadOnlyList<ImportedFile> imported,
        IReadOnlyList<SkippedFile> skipped,
        int ignoredCount,
        TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(imported);
        ArgumentNullException.ThrowIfNull(skipped);

        SourceFolder = sourceFolder;
        Imported = imported;
        Skipped = skipped;
        IgnoredCount = ignoredCount;
        Elapsed = elapsed;

        var bySlug = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in imported)
        {
            bySlug[file.Slug] = bySlug.GetValueOrDefault(file.Slug) + 1;
        }

        ImportedBySlug = bySlug;
        TotalBytesWritten = imported.Sum(file => file.BytesWritten);
    }

    public string SourceFolder { get; }

    public IReadOnlyList<ImportedFile> Imported { get; }

    public IReadOnlyList<SkippedFile> Skipped { get; }

    /// <summary>Files with a non-image extension that were never candidates.</summary>
    public int IgnoredCount { get; }

    public TimeSpan Elapsed { get; }

    /// <summary>How many photos each category received, by slug, in slug order.</summary>
    public IReadOnlyDictionary<string, int> ImportedBySlug { get; }

    /// <summary>Bytes of WebP variants written to the media folder; the originals are never counted because they are never copied.</summary>
    public long TotalBytesWritten { get; }
}
