using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Infrastructure.Media;
using RacheliOstPhoto.Infrastructure.Options;
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace RacheliOstPhoto.Infrastructure.Tests.Media;

/// <summary>Exercises the file layout <c>{root}/{variant}/{storageKey}.webp</c> in a fresh temporary folder per test.</summary>
public sealed class LocalMediaStorageTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "rop-media-tests", Guid.NewGuid().ToString("N"));
    private readonly LocalMediaStorage _storage;

    public LocalMediaStorageTests()
    {
        // The alias avoids a clash between the Options class and the project's Options namespace.
        _storage = new LocalMediaStorage(OptionsFactory.Create(new MediaOptions { RootPath = _root }));
    }

    [Fact]
    public async Task SaveAsync_WritesEachVariantUnderItsOwnFolder()
    {
        var storageKey = Guid.CreateVersion7();

        await SaveAllVariantsAsync(storageKey);

        foreach (var variant in MediaVariants.All)
        {
            Assert.True(File.Exists(PathFor(variant, storageKey)), $"{variant} file should exist.");
        }

        // The write goes through a temporary file that must be gone once the move completed.
        Assert.Empty(Directory.GetFiles(_root, "*.tmp", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task OpenReadAsync_ReturnsTheSavedBytes_AndNullWhenMissing()
    {
        var storageKey = Guid.CreateVersion7();
        byte[] bytes = [10, 20, 30, 40, 50];

        await using (var content = new MemoryStream(bytes))
        {
            await _storage.SaveAsync(MediaVariant.Medium, storageKey, content, CancellationToken.None);
        }

        var result = await _storage.OpenReadAsync(MediaVariant.Medium, storageKey, CancellationToken.None);

        Assert.NotNull(result);
        await using (result.Content)
        {
            Assert.Equal(bytes.Length, result.Length);

            using var copy = new MemoryStream();
            await result.Content.CopyToAsync(copy, CancellationToken.None);
            Assert.Equal(bytes, copy.ToArray());
        }

        Assert.Null(await _storage.OpenReadAsync(MediaVariant.Thumb, storageKey, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_RemovesEveryVariant_AndToleratesMissingFiles()
    {
        var storageKey = Guid.CreateVersion7();
        await SaveAllVariantsAsync(storageKey);

        await _storage.DeleteAsync(storageKey, CancellationToken.None);

        foreach (var variant in MediaVariants.All)
        {
            Assert.False(File.Exists(PathFor(variant, storageKey)), $"{variant} file should be gone.");
        }

        // Deleting again, or deleting a key that was never stored, is not an error.
        await _storage.DeleteAsync(storageKey, CancellationToken.None);
        await _storage.DeleteAsync(Guid.CreateVersion7(), CancellationToken.None);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    private async Task SaveAllVariantsAsync(Guid storageKey)
    {
        foreach (var variant in MediaVariants.All)
        {
            await using var content = new MemoryStream([1, 2, 3, (byte)variant]);
            await _storage.SaveAsync(variant, storageKey, content, CancellationToken.None);
        }
    }

    private string PathFor(MediaVariant variant, Guid storageKey) =>
        Path.Combine(_root, variant.Name(), $"{storageKey}.webp");
}
