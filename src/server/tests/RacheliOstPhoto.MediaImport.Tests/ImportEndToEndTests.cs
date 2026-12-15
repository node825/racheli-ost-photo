using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Infrastructure.Persistence;
using SkiaSharp;

namespace RacheliOstPhoto.MediaImport.Tests;

/// <summary>
/// Runs the tool's real host (AddInfrastructure, SkiaSharp, local storage) against an in-memory SQLite database
/// seeded from the repository's seed files. The database is a named shared-cache memory database; it lives as long
/// as the connection this class keeps open, so every scope the tool creates sees the same tables.
/// </summary>
public sealed class ImportEndToEndTests : IDisposable
{
    private readonly string _workFolder = Path.Combine(Path.GetTempPath(), "rop-media-import-tests", Guid.NewGuid().ToString("N"));
    private readonly string _connectionString;
    private readonly SqliteConnection _keepAlive;

    public ImportEndToEndTests()
    {
        _connectionString = $"Data Source=rop-import-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    [Fact]
    public async Task Run_RealImagesBecomeUnpublishedPhotosWithThreeVariants_FakeImageIsSkipped()
    {
        var map = PrefixMap.Load(RepositoryPaths.MapFile);

        // The prefix is Hebrew; it is read from the mapping file at run time and never written in code.
        var numbered = map.Prefixes[0];
        var numberedFileName = numbered.Prefix + " (7).jpg";

        var source = Path.Combine(_workFolder, "source");
        Directory.CreateDirectory(source);
        File.Copy(RepositoryPaths.ExifFixture, Path.Combine(source, numberedFileName));
        WritePng(Path.Combine(source, "IMG_0042.png"));
        await File.WriteAllTextAsync(Path.Combine(source, "notes (3).jpg"), "not an image at all", CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(source, "desktop.ini"), "[.ShellClassInfo]", CancellationToken.None);

        var mediaRoot = Path.Combine(_workFolder, "media");
        var arguments = new ImportArguments(source, RepositoryPaths.MapFile, mediaRoot, _connectionString, DryRun: false);

        using var host = ImportHost.Create(arguments, new Dictionary<string, string?>
        {
            ["Seed:Enabled"] = "true",
            ["Seed:Folder"] = RepositoryPaths.SeedFolder,
            ["Seed:AdminPassword"] = "Media-Import-Tests-Pass-1!",
        });

        await host.StartAsync(CancellationToken.None);
        await host.Services.InitializeDatabaseAsync(applyMigrations: true, CancellationToken.None);

        var plan = ImportPlan.Build(source, map);
        ImportReport report;

        await using (var scope = host.Services.CreateAsyncScope())
        {
            report = await scope.ServiceProvider.GetRequiredService<ImportService>().RunAsync(plan, CancellationToken.None);
        }

        // The report.
        Assert.Equal(2, report.Imported.Count);
        var skipped = Assert.Single(report.Skipped);
        Assert.Equal("notes (3).jpg", skipped.FileName);
        Assert.Contains("leading bytes", skipped.Reason, StringComparison.Ordinal);
        Assert.Equal(1, report.IgnoredCount);
        Assert.Equal(new Dictionary<string, int> { [numbered.Slug] = 1, ["family"] = 1 }, report.ImportedBySlug);
        Assert.True(report.TotalBytesWritten > 0);
        Assert.True(report.Elapsed > TimeSpan.Zero);

        // The rows.
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var keys = report.Imported.Select(file => file.StorageKey).ToList();
            var photos = await context.Photos.Where(photo => keys.Contains(photo.StorageKey)).ToListAsync(CancellationToken.None);
            var categories = await context.Categories.ToDictionaryAsync(category => category.Id, category => category.Slug, CancellationToken.None);

            Assert.Equal(2, photos.Count);
            Assert.All(photos, photo => Assert.False(photo.IsPublished));

            var fixture = Assert.Single(photos, photo => photo.SortOrder == 7);
            Assert.Equal(numbered.Slug, categories[fixture.CategoryId]);
            Assert.Equal(numberedFileName, fixture.OriginalFileName); // a numbered category file keeps its name
            Assert.Equal(1000, fixture.Width);
            Assert.Equal(1600, fixture.Height);

            var png = Assert.Single(photos, photo => photo.SortOrder == 42);
            Assert.Equal("family", categories[png.CategoryId]);
            Assert.Equal("IMG_0042.png", png.OriginalFileName);
        }

        // The files: three WebP variants per photo, nothing else, and no original anywhere under the media root.
        foreach (var imported in report.Imported)
        {
            foreach (var variant in MediaVariants.All)
            {
                var path = Path.Combine(mediaRoot, variant.Name(), $"{imported.StorageKey}.webp");
                Assert.True(File.Exists(path), $"Missing {path}");

                var header = new byte[ImageSignatures.HeaderLength];
                await using var stream = File.OpenRead(path);
                _ = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, CancellationToken.None);
                Assert.Equal(ImageSignatures.WebP, ImageSignatures.Detect(header));
            }
        }

        Assert.Equal(6, Directory.EnumerateFiles(mediaRoot, "*", SearchOption.AllDirectories).Count());

        await host.StopAsync(CancellationToken.None);
    }

    public void Dispose()
    {
        _keepAlive.Dispose();

        try
        {
            if (Directory.Exists(_workFolder))
            {
                Directory.Delete(_workFolder, recursive: true);
            }
        }
        catch (IOException)
        {
            // Best effort: a leftover temp folder is harmless.
        }
    }

    private static void WritePng(string path)
    {
        using var bitmap = new SKBitmap(300, 200);
        bitmap.Erase(new SKColor(201, 76, 115));
        using var png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        using var file = File.Create(path);
        png.SaveTo(file);
    }
}
