using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using RacheliOstPhoto.Api.Http;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// The admin photo endpoints end to end: a real JPEG goes through the image pipeline, is published, edited,
/// reordered and deleted again, so the shared seed data is left exactly as it was found.
/// </summary>
[Collection(SharedApi.Name)]
public class AdminPhotoEndpointsTests(ApiFactory factory)
{
    private const string UploadEndpointName = "AdminUploadPhotos";
    private static readonly Uri PhotosUri = new("/api/v1/admin/photos", UriKind.Relative);
    private static readonly string FixturePath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sample-with-exif.jpg");

    [Fact]
    public async Task Upload_Publish_Edit_Reorder_Delete_RoundTrip()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        using var visitor = factory.CreateClient();
        var studioId = await visitor.GetCategoryIdAsync("studio");

        using var upload = await UploadAsync(admin, studioId, await File.ReadAllBytesAsync(FixturePath), "sample-with-exif.jpg");
        var uploadBody = await JsonAssert.ReadAsync(upload);

        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var photo = Assert.Single(uploadBody.AsArray());
        var photoId = photo.Str("id");
        var photoUri = new Uri($"/api/v1/admin/photos/{photoId}", UriKind.Relative);
        var thumbUri = new Uri(photo!["urls"].Str("thumb"), UriKind.Relative);
        HttpStatusCode deleteStatus;

        try
        {
            Assert.False(photo.Bool("isPublished"));
            Assert.Equal(studioId, photo.Str("categoryId"));
            // The source is 1600x1000 with EXIF orientation 6; the pipeline applies the rotation, so the stored image is portrait.
            Assert.Equal(1000, photo.Int("width"));
            Assert.Equal(1600, photo.Int("height"));

            using (var thumb = await visitor.GetAsync(thumbUri, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.OK, thumb.StatusCode);
                Assert.Equal("image/webp", thumb.Content.Headers.ContentType?.MediaType);
            }

            Assert.Contains(photoId, await admin.GetPageIdsAsync("/api/v1/admin/photos?category=studio&status=Unpublished&pageSize=100"));
            Assert.DoesNotContain(photoId, await visitor.GetPageIdsAsync("/api/v1/photos?category=studio&pageSize=100"));

            using (var publish = await admin.PatchAsJsonAsync(new Uri($"/api/v1/admin/photos/{photoId}/published", UriKind.Relative), new { isPublished = true }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.OK, publish.StatusCode);
                Assert.True((await JsonAssert.ReadAsync(publish)).Bool("isPublished"));
            }

            Assert.Contains(photoId, await visitor.GetPageIdsAsync("/api/v1/photos?category=studio&pageSize=100"));

            using (var reorder = await admin.PutAsJsonAsync(new Uri("/api/v1/admin/photos/reorder", UriKind.Relative), new[] { new { id = photoId, sortOrder = 42 } }, CancellationToken.None))
            {
                Assert.Equal(HttpStatusCode.NoContent, reorder.StatusCode);
            }

            var edit = new { altHe = "Alt text for the Hebrew slot", altEn = "Studio portrait", categoryId = studioId, takenAt = "2026-01-15", isFeatured = true };
            using (var update = await admin.PutAsJsonAsync(photoUri, edit, CancellationToken.None))
            {
                var updated = await JsonAssert.ReadAsync(update);
                Assert.Equal(HttpStatusCode.OK, update.StatusCode);
                Assert.Equal("Studio portrait", updated.Str("altEn"));
                Assert.Equal("2026-01-15", updated.Str("takenAt"));
                Assert.True(updated.Bool("isFeatured"));
                Assert.Equal(42, updated.Int("sortOrder")); // the reorder above is visible in the full DTO
            }
        }
        finally
        {
            using var delete = await admin.DeleteAsync(photoUri, CancellationToken.None);
            deleteStatus = delete.StatusCode;
        }

        Assert.Equal(HttpStatusCode.NoContent, deleteStatus);

        using var gone = await visitor.GetAsync(thumbUri, CancellationToken.None);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Upload_TextFileRenamedAsJpeg_Returns400NamingTheFile()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var studioId = await admin.GetCategoryIdAsync("studio");

        using var response = await UploadAsync(admin, studioId, "This is a text file, not a photo."u8.ToArray(), "notes.jpg");
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("validation.failed", problem.Str("errorCode"));
        var fileErrors = problem["errors"]!["files[0]"]!.AsArray().Select(code => code!.GetValue<string>());
        Assert.Contains("photo.invalid_image", fileErrors);
        Assert.False(string.IsNullOrEmpty(problem.Str("traceId")));
    }

    [Fact]
    public async Task Upload_WithoutToken_Returns401ProblemDetails()
    {
        using var visitor = factory.CreateClient();

        using var response = await UploadAsync(visitor, Guid.NewGuid().ToString(), [0xFF, 0xD8, 0xFF], "sample.jpg");
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("auth.unauthorized", problem.Str("errorCode"));
    }

    [Fact]
    public void Upload_DeclaresTransportLimitsForTenFilesOfTwentyMegabytes()
    {
        // The TestServer has no IHttpMaxRequestBodySizeFeature, so the limit cannot be observed through a request here;
        // the metadata is what EndpointRoutingMiddleware (body size) and the form reader (multipart limit) consume.
        var endpoint = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .Single(candidate => candidate.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName == UploadEndpointName);

        Assert.True(UploadRequestLimits.MaxRequestBodyBytes > 10 * 20L * 1024 * 1024);
        Assert.Equal<long?>(UploadRequestLimits.MaxRequestBodyBytes, endpoint.Metadata.GetMetadata<IRequestSizeLimitMetadata>()?.MaxRequestBodySize);
        Assert.Equal<long?>(UploadRequestLimits.MaxRequestBodyBytes, endpoint.Metadata.GetMetadata<IFormOptionsMetadata>()?.MultipartBodyLengthLimit);
        Assert.False(endpoint.Metadata.GetMetadata<IAntiforgeryMetadata>()?.RequiresValidation);
    }

    /// <summary>Posts one file as the admin screen does: field <c>categoryId</c> plus one <c>files</c> part with a content type.</summary>
    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string categoryId, byte[] bytes, string fileName)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(categoryId), "categoryId");

        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        form.Add(file, "files", fileName);

        return await client.PostAsync(PhotosUri, form, CancellationToken.None);
    }
}
