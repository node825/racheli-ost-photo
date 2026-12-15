using RacheliOstPhoto.Application.Common.Media;

namespace RacheliOstPhoto.Application.Common.Interfaces;

/// <summary>
/// Where the WebP variants live. <c>LocalMediaStorage</c> writes to the media folder; a Cloudflare R2
/// implementation is a backlog item. Keys are the photo's <c>StorageKey</c>; files are <c>{variant}/{key}.webp</c>.
/// </summary>
public interface IMediaStorage
{
    Task SaveAsync(MediaVariant variant, Guid storageKey, Stream content, CancellationToken cancellationToken);

    /// <summary>Opens one variant for reading, or returns null when it does not exist. The caller disposes the stream.</summary>
    Task<MediaReadResult?> OpenReadAsync(MediaVariant variant, Guid storageKey, CancellationToken cancellationToken);

    /// <summary>Removes every variant of the photo. Missing files are not an error.</summary>
    Task DeleteAsync(Guid storageKey, CancellationToken cancellationToken);
}

/// <summary>A readable variant: the content stream plus what HTTP caching needs.</summary>
public sealed record MediaReadResult(Stream Content, long Length, DateTimeOffset LastModifiedUtc);
