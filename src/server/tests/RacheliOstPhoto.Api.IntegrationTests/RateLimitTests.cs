using System.Net;
using System.Net.Http.Json;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>
/// A host of its own for the one class that spends a whole rate-limit budget. Every test client of a host shares one
/// per-IP partition, so doing this inside <see cref="SharedApi"/> would starve the other classes. Collections run
/// sequentially (see AssemblyInfo.cs), so this factory never starts while the shared one is starting.
/// </summary>
[CollectionDefinition(Name)]
public sealed class RateLimitedApi : ICollectionFixture<ApiFactory>
{
    public const string Name = "RateLimitedApi";
}

[Collection(RateLimitedApi.Name)]
public class RateLimitTests(ApiFactory factory)
{
    /// <summary>The client-logs policy of RateLimitPolicies: 30 requests per minute per IP.</summary>
    private const int ClientLogsPermitLimit = 30;

    private static readonly Uri ClientLogsUri = new("/api/v1/client-logs", UriKind.Relative);

    [Fact]
    public async Task ClientLogs_ThirtyFirstRequestInAMinute_Returns429ProblemDetailsWithRetryAfter()
    {
        using var client = factory.CreateClient();
        var body = new { level = "Error", message = "Rate limit probe", url = "http://localhost:5173/he" };

        for (var attempt = 1; attempt <= ClientLogsPermitLimit; attempt++)
        {
            using var accepted = await client.PostAsJsonAsync(ClientLogsUri, body, CancellationToken.None);
            Assert.True(accepted.StatusCode == HttpStatusCode.Accepted, $"Request {attempt} of {ClientLogsPermitLimit} answered {(int)accepted.StatusCode}.");
        }

        using var rejected = await client.PostAsJsonAsync(ClientLogsUri, body, CancellationToken.None);
        var problem = await JsonAssert.ReadAsync(rejected);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.Equal(429, problem.Int("status"));
        Assert.Equal("rate_limit.exceeded", problem.Str("errorCode"));
        Assert.Equal("Too many requests", problem.Str("title"));
        Assert.EndsWith("/errors/rate-limit", problem.Str("type"), StringComparison.Ordinal);
        Assert.Equal(rejected.Headers.GetValues("X-Correlation-Id").Single(), problem.Str("traceId"));

        var retryAfter = rejected.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.Zero, TimeSpan.FromMinutes(1));
    }
}
