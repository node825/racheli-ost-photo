using System.Net;

namespace RacheliOstPhoto.Api.IntegrationTests;

[Collection(SharedApi.Name)]
public class ErrorContractTests(ApiFactory factory)
{
    [Fact]
    public async Task UnhandledException_Returns500ProblemDetails_WithTraceIdAndWithoutExceptionText()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/dev/throw", UriKind.Relative), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("server.unhandled", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
        Assert.Null(problem["detail"]);
    }

    [Fact]
    public async Task CorrelationId_FromClient_IsEchoedAndUsedAsTraceId()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Correlation-Id", "test-correlation-0001");

        using var response = await client.GetAsync(new Uri("/api/v1/categories/none-here", UriKind.Relative), CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal("test-correlation-0001", response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("test-correlation-0001", problem.Str("traceId"));
    }

    [Fact]
    public async Task MalformedJsonBody_Returns400ProblemDetails_NotA500()
    {
        using var client = factory.CreateClient();
        using var body = new StringContent("{ this is not json", System.Text.Encoding.UTF8, "application/json");

        using var response = await client.PostAsync(new Uri("/api/v1/client-logs", UriKind.Relative), body, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("request.invalid", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task SecurityHeaders_ArePresent()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/packages", UriKind.Relative), CancellationToken.None);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'self'", response.Headers.GetValues("Content-Security-Policy").Single(), StringComparison.Ordinal);
    }
}
