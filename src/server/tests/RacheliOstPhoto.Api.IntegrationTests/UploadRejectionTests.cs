using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// What the upload refuses: wrong magic bytes, a declared type that disagrees with the bytes, more
/// than ten files, a file over 20 MB, and no token. Nothing here creates a photo, so there is nothing to clean up.
/// </summary>
[Collection(SharedApi.Name)]
public class UploadRejectionTests(ApiFactory factory)
{
    private const string Jpeg = "image/jpeg";
    private static readonly Uri PhotosUri = new("/api/v1/admin/photos", UriKind.Relative);
    private static readonly byte[] JpegHeader = [0xFF, 0xD8, 0xFF, 0xE0];
    private static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];

    [Fact]
    public async Task WrongMagicBytes_TextRenamedAsJpeg_Returns400NamingTheFile()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var studioId = await admin.GetCategoryIdAsync("studio");

        using var response = await UploadAsync(admin, studioId, ("notes.jpg", Jpeg, "This is a text file, not a photo."u8.ToArray()));
        var problem = await JsonAssert.ReadAsync(response);

        AssertValidationProblem(response, problem);
        Assert.Contains("photo.invalid_image", FieldCodes(problem, "files[0]"));
    }

    [Fact]
    public async Task DeclaredTypeDisagreesWithBytes_PngSentAsJpeg_Returns400()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var studioId = await admin.GetCategoryIdAsync("studio");

        using var response = await UploadAsync(admin, studioId, ("really-a-png.jpg", Jpeg, PngHeader));
        var problem = await JsonAssert.ReadAsync(response);

        AssertValidationProblem(response, problem);
        Assert.Contains("photo.invalid_image", FieldCodes(problem, "files[0]"));
    }

    [Fact]
    public async Task ElevenFiles_Returns400CountInvalid()
    {
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var studioId = await admin.GetCategoryIdAsync("studio");
        var files = Enumerable.Range(0, 11).Select(index => ($"photo-{index}.jpg", Jpeg, JpegHeader)).ToArray();

        using var response = await UploadAsync(admin, studioId, files);
        var problem = await JsonAssert.ReadAsync(response);

        AssertValidationProblem(response, problem);
        Assert.Contains("photo.files.count_invalid", AllCodes(problem));
    }

    [Fact]
    public async Task OversizeFile_TwentyOneMegabytes_IsRejectedAsProblemDetails()
    {
        // The TestServer has no IHttpMaxRequestBodySizeFeature, so Kestrel's 413 cannot happen here: the body reaches
        // the endpoint and the command's 20 MB rule answers 400 validation.failed with photo.file.too_large on
        // files[0].length. Behind Kestrel a far larger request (over about 201 MB) would be cut off with 413
        // request.too_large instead; both shapes are accepted so the test documents the contract, not the transport.
        using var admin = await factory.CreateAuthenticatedClientAsync();
        var studioId = await admin.GetCategoryIdAsync("studio");
        var oversize = new byte[21 * 1024 * 1024];
        JpegHeader.CopyTo(oversize, 0);

        using var response = await UploadAsync(admin, studioId, ("huge.jpg", Jpeg, oversize));
        var problem = await JsonAssert.ReadAsync(response);

        Assert.True(
            response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.RequestEntityTooLarge,
            $"Expected 400 or 413 but got {(int)response.StatusCode}.");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal((int)response.StatusCode, problem.Int("status"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));

        var tooLarge = problem.Str("errorCode") == "request.too_large" || AllCodes(problem).Contains("photo.file.too_large");
        Assert.True(tooLarge, $"Neither request.too_large nor photo.file.too_large in {problem.ToJsonString()}");
    }

    [Fact]
    public async Task WithoutToken_Returns401BeforeAnyFileIsRead()
    {
        using var visitor = factory.CreateClient();

        using var response = await UploadAsync(visitor, Guid.NewGuid().ToString(), ("sample.jpg", Jpeg, JpegHeader));
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("auth.unauthorized", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    private static void AssertValidationProblem(HttpResponseMessage response, JsonNode problem)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("validation.failed", problem.Str("errorCode"));
        Assert.Equal(400, problem.Int("status"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    private static IEnumerable<string> FieldCodes(JsonNode problem, string field) =>
        (problem["errors"]?[field]?.AsArray() ?? throw new InvalidOperationException($"No errors for '{field}' in {problem.ToJsonString()}"))
        .Select(code => code!.GetValue<string>());

    /// <summary>Every error code regardless of the field name, for rules whose field key is not the point of the test.</summary>
    private static IEnumerable<string> AllCodes(JsonNode problem) =>
        (problem["errors"]?.AsObject() ?? [])
        .SelectMany(field => field.Value!.AsArray())
        .Select(code => code!.GetValue<string>());

    /// <summary>Posts the form as the admin screen does: field <c>categoryId</c> plus one <c>files</c> part per file.</summary>
    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string categoryId, params (string FileName, string ContentType, byte[] Bytes)[] files)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(categoryId), "categoryId");

        foreach (var (fileName, contentType, bytes) in files)
        {
            var part = new ByteArrayContent(bytes);
            part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
            form.Add(part, "files", fileName);
        }

        return await client.PostAsync(PhotosUri, form, CancellationToken.None);
    }
}
