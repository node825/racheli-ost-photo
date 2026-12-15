using System.Net;
using System.Net.Http.Headers;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// Media serving: one uploaded photo is read back as WebP with a one-year immutable cache header
/// and an ETag that answers 304, nothing but <c>.webp</c> under the three variant folders is reachable, and the
/// original never reaches the disk. The photo is deleted at the end so the shared seed data is left as found.
/// </summary>
[Collection(SharedApi.Name)]
public class MediaTests(ApiFactory factory)
{
    private const string ExpectedCacheControl = "public, max-age=31536000, immutable";
    private static readonly string[] VariantFolders = ["thumb", "medium", "large"];
    private static readonly byte[] JpegSignature = [0xFF, 0xD8, 0xFF];
    private static readonly Uri PhotosUri = new("/api/v1/admin/photos", UriKind.Relative);
    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-with-exif.jpg");

    [Fact]
    public async Task Thumb_IsCachedImmutableWebp_OriginalIsNeitherServedNorStored()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        using var visitor = factory.CreateClient();
        var original = await File.ReadAllBytesAsync(FixturePath);
        var studioId = await visitor.GetCategoryIdAsync("studio");

        var (photoId, storageKey) = await UploadAsync(admin, studioId, original);
        var photoUri = new Uri($"/api/v1/admin/photos/{photoId}", UriKind.Relative);

        try
        {
            EntityTagHeaderValue etag;

            using (var thumb = await visitor.GetAsync(new Uri($"/media/thumb/{storageKey}.webp", UriKind.Relative), CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.OK, thumb.StatusCode);
                Assert.Equal("image/webp", thumb.Content.Headers.ContentType?.MediaType);
                Assert.Equal(ExpectedCacheControl, thumb.Headers.CacheControl?.ToString());
                Assert.NotNull(thumb.Headers.ETag);
                etag = thumb.Headers.ETag;

                var bytes = await thumb.Content.ReadAsByteArrayAsync(CancellationToken.None);
                Assert.Equal("RIFF"u8.ToArray(), bytes[..4]);
                Assert.Equal("WEBP"u8.ToArray(), bytes[8..12]);
            }

            using var conditional = new HttpRequestMessage(HttpMethod.Get, new Uri($"/media/thumb/{storageKey}.webp", UriKind.Relative));
            conditional.Headers.IfNoneMatch.Add(etag);
            using (var notModified = await visitor.SendAsync(conditional, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.NotModified, notModified.StatusCode);
            }

            foreach (var variant in VariantFolders)
            {
                using var ok = await visitor.GetAsync(new Uri($"/media/{variant}/{storageKey}.webp", UriKind.Relative), CancellationToken.None);
                Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
            }

            // Originals are never served: neither an "original" variant nor any other extension exists.
            foreach (var path in new[] { $"/media/original/{storageKey}.jpg", $"/media/original/{storageKey}.webp", $"/media/thumb/{storageKey}.jpg", $"/media/thumb/{storageKey}" })
            {
                using var notFound = await visitor.GetAsync(new Uri(path, UriKind.Relative), CancellationToken.None);
                Assert.True(notFound.StatusCode == HttpStatusCode.NotFound, $"{path} answered {(int)notFound.StatusCode}.");
            }

            AssertOnlyVariantsOnDisk(original);
        }
        finally
        {
            using var delete = await admin.DeleteAsync(photoUri, CancellationToken.None);
            Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        }

        using var gone = await visitor.GetAsync(new Uri($"/media/thumb/{storageKey}.webp", UriKind.Relative), CancellationToken.None);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    /// <summary>The media root holds only the three variant folders, only .webp files, and nothing with the original's bytes.</summary>
    private void AssertOnlyVariantsOnDisk(byte[] original)
    {
        var root = factory.MediaRoot;
        Assert.True(Directory.Exists(root), $"Media root {root} does not exist.");

        var folders = Directory.GetDirectories(root).Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(VariantFolders.Order(StringComparer.Ordinal).ToArray(), folders);
        Assert.Empty(Directory.GetFiles(root));

        var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories);
        Assert.NotEmpty(files);

        foreach (var file in files)
        {
            Assert.Equal(".webp", Path.GetExtension(file));
            var bytes = File.ReadAllBytes(file);
            Assert.False(bytes.AsSpan().SequenceEqual(original), $"{file} holds the original's bytes.");
            Assert.False(bytes.AsSpan().StartsWith(JpegSignature), $"{file} is a JPEG.");
        }
    }

    private static async Task<(string PhotoId, Guid StorageKey)> UploadAsync(HttpClient admin, string categoryId, byte[] bytes)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(categoryId), "categoryId");
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "files", "sample-with-exif.jpg");

        using var upload = await admin.PostAsync(PhotosUri, form, CancellationToken.None);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);

        var photo = Assert.Single((await JsonAssert.ReadAsync(upload)).AsArray());
        var thumbUrl = photo!["urls"].Str("thumb"); // /media/thumb/{storageKey}.webp
        var fileName = thumbUrl[(thumbUrl.LastIndexOf('/') + 1)..];
        var storageKey = Guid.ParseExact(Path.GetFileNameWithoutExtension(fileName), "D");

        return (photo.Str("id"), storageKey);
    }
}
