namespace RacheliOstPhoto.MediaImport.Tests;

public class ReportPrinterTests
{
    [Fact]
    public void Print_ListsCategoryCountsSkippedFilesBytesAndElapsed()
    {
        var key = Guid.CreateVersion7();
        var report = new ImportReport(
            "C:/originals",
            [
                new ImportedFile("studio (1).jpg", "studio", key, 1, 1000),
                new ImportedFile("studio (2).jpg", "studio", key, 2, 1000),
                new ImportedFile("IMG_0001.jpg", "family", key, 1, 1_048_576),
            ],
            [new SkippedFile("broken.jpg", "cannot be decoded")],
            ignoredCount: 2,
            elapsed: TimeSpan.FromSeconds(3.25));

        using var output = new StringWriter();
        ReportPrinter.Print(report, output);
        var text = output.ToString();

        Assert.Contains("Imported:      3 photo(s), all unpublished", text, StringComparison.Ordinal);
        Assert.Contains("family               1", text, StringComparison.Ordinal);
        Assert.Contains("studio               2", text, StringComparison.Ordinal);
        Assert.Contains("broken.jpg: cannot be decoded", text, StringComparison.Ordinal);
        Assert.Contains("1,050,576 bytes (1.0 MB)", text, StringComparison.Ordinal);
        Assert.Contains("Elapsed:       3.3 s", text, StringComparison.Ordinal);
        Assert.Contains("Ignored:       2", text, StringComparison.Ordinal);
    }

    [Fact]
    public void ImportReport_AggregatesCountsAndBytes()
    {
        var report = new ImportReport(
            "source",
            [new ImportedFile("a.jpg", "outdoor", Guid.CreateVersion7(), 0, 10), new ImportedFile("b.jpg", "outdoor", Guid.CreateVersion7(), 1, 5)],
            [],
            0,
            TimeSpan.Zero);

        Assert.Equal(15, report.TotalBytesWritten);
        Assert.Equal(2, report.ImportedBySlug["outdoor"]);
        Assert.Empty(report.Skipped);
    }
}
