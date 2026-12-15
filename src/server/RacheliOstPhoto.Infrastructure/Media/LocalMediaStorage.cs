using Microsoft.Extensions.Options;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Application.Common.Media;
using RacheliOstPhoto.Infrastructure.Options;

namespace RacheliOstPhoto.Infrastructure.Media;

/// <summary>
/// Stores variants as <c>{root}/{variant}/{storageKey}.webp</c> under <c>Media:RootPath</c>.
/// Writes go to a temporary file first and are moved into place, so a crash never leaves a half-written image.
/// </summary>
internal sealed class LocalMediaStorage(IOptions<MediaOptions> options) : IMediaStorage
{
    private const int BufferSize = 81920;

    private readonly string _root = MediaPaths.EnsureRoot(options.Value);

    public async Task SaveAsync(MediaVariant variant, Guid storageKey, Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);

        var path = PathFor(variant, storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var temporary = path + ".tmp";

        await using (var file = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
        {
            await content.CopyToAsync(file, cancellationToken);
        }

        File.Move(temporary, path, overwrite: true);
    }

    public Task<MediaReadResult?> OpenReadAsync(MediaVariant variant, Guid storageKey, CancellationToken cancellationToken)
    {
        var info = new FileInfo(PathFor(variant, storageKey));

        if (!info.Exists)
        {
            return Task.FromResult<MediaReadResult?>(null);
        }

        var stream = new FileStream(
            info.FullName,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            BufferSize,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var result = new MediaReadResult(stream, info.Length, new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero));
        return Task.FromResult<MediaReadResult?>(result);
    }

    public Task DeleteAsync(Guid storageKey, CancellationToken cancellationToken)
    {
        foreach (var variant in MediaVariants.All)
        {
            var path = PathFor(variant, storageKey);

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        return Task.CompletedTask;
    }

    private string PathFor(MediaVariant variant, Guid storageKey) =>
        Path.Combine(_root, variant.Name(), $"{storageKey}.webp");
}
