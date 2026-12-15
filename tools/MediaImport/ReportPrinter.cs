using System.Globalization;

namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// Renders the end-of-run <see cref="ImportReport"/> for the console: per-category counts, every skipped file with
/// its reason, bytes written and elapsed time. Plain text, so it reads the same in the npm output and in a log.
/// </summary>
public static class ReportPrinter
{
    public static void Print(ImportReport report, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine();
        output.WriteLine("Import report");
        output.WriteLine($"  Source:        {report.SourceFolder}");
        output.WriteLine(Invariant($"  Imported:      {report.Imported.Count} photo(s), all unpublished"));
        output.WriteLine(Invariant($"  Skipped:       {report.Skipped.Count}"));
        output.WriteLine(Invariant($"  Ignored:       {report.IgnoredCount} (not an image extension)"));
        output.WriteLine($"  Bytes written: {FormatBytes(report.TotalBytesWritten)}");
        output.WriteLine(Invariant($"  Elapsed:       {report.Elapsed.TotalSeconds:0.0} s"));

        if (report.ImportedBySlug.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Per category:");

            foreach (var (slug, count) in report.ImportedBySlug)
            {
                output.WriteLine(Invariant($"  {slug,-16} {count,5}"));
            }
        }

        if (report.Skipped.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Skipped files:");

            foreach (var skipped in report.Skipped)
            {
                output.WriteLine($"  {skipped.FileName}: {skipped.Reason}");
            }
        }
    }

    /// <summary>Bytes with a thousands separator plus the rounded MB figure the limits are stated in.</summary>
    public static string FormatBytes(long bytes)
    {
        var megabytes = bytes / (1024.0 * 1024.0);
        return string.Create(CultureInfo.InvariantCulture, $"{bytes:N0} bytes ({megabytes:0.0} MB)");
    }

    private static string Invariant(FormattableString text) => FormattableString.Invariant(text);
}
