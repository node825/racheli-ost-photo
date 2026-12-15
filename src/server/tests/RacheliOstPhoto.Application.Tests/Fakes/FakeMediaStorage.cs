using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Application.Tests.Fakes;

/// <summary>Keeps the saved variants in memory, keyed by storage key and variant, and remembers every delete.</summary>
internal sealed class FakeMediaStorage : IMediaStorage
{
    public Dictionary<(Guid StorageKey, MediaVariant Variant), byte[]> Files { get; } = [];

    public List<Guid> Deleted { get; } = [];

    public async Task SaveAsync(MediaVariant variant, Guid storageKey, Stream content, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        Files[(storageKey, variant)] = copy.ToArray();
    }

    public Task<MediaReadResult?> OpenReadAsync(MediaVariant variant, Guid storageKey, CancellationToken cancellationToken)
    {
        if (!Files.TryGetValue((storageKey, variant), out var bytes))
        {
            return Task.FromResult<MediaReadResult?>(null);
        }

        var result = new MediaReadResult(new MemoryStream(bytes, writable: false), bytes.Length, DateTimeOffset.UnixEpoch);
        return Task.FromResult<MediaReadResult?>(result);
    }

    public Task DeleteAsync(Guid storageKey, CancellationToken cancellationToken)
    {
        Deleted.Add(storageKey);

        foreach (var key in Files.Keys.Where(key => key.StorageKey == storageKey).ToList())
        {
            Files.Remove(key);
        }

        return Task.CompletedTask;
    }
}
