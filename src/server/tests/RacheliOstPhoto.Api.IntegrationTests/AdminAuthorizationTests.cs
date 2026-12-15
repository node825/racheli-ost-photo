using System.Net;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>The admin group as a whole: the policy answers 401 ProblemDetails before any handler runs, and a token opens it.</summary>
[Collection(SharedApi.Name)]
public class AdminAuthorizationTests(ApiFactory factory)
{
    private static readonly Uri DashboardUri = new("/api/v1/admin/dashboard", UriKind.Relative);
    private static readonly string[] CountNames = ["newRequests", "requestsThisMonth", "unpublishedPhotos", "publishedPhotos", "totalPhotos"];

    [Fact]
    public async Task Dashboard_WithoutToken_Returns401ProblemDetails()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(DashboardUri, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("auth.unauthorized", problem.Str("errorCode"));
        Assert.Equal(response.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));
    }

    [Fact]
    public async Task Dashboard_WithToken_ReturnsConsistentCounts()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(DashboardUri, CancellationToken.None);
        var summary = await JsonAssert.ReadAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.All(CountNames, name => Assert.InRange(summary.Int(name), 0, int.MaxValue));
        Assert.Equal(summary.Int("totalPhotos"), summary.Int("publishedPhotos") + summary.Int("unpublishedPhotos"));
        Assert.InRange(summary.Arr("latestRequests").Count, 0, 5);
    }
}
