using System.Net;
using System.Net.Http.Json;

namespace RacheliOstPhoto.Api.IntegrationTests;

[Collection(SharedApi.Name)]
public class HealthTests(ApiFactory factory)
{
    [Fact]
    public async Task Health_ReportsHealthyDatabaseAndMediaFolder()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), CancellationToken.None);
        var report = await response.Content.ReadFromJsonAsync<HealthReportDto>(CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(report);
        Assert.Equal("Healthy", report.Status);
        Assert.Contains(report.Checks, check => check.Name == "database" && check.Status == "Healthy");
        Assert.Contains(report.Checks, check => check.Name == "media-folder" && check.Status == "Healthy");
    }

    [Fact]
    public async Task HealthUi_ReturnsAnHtmlPage()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ui", UriKind.Relative), CancellationToken.None);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("text/html", response.Content.Headers.ContentType?.MediaType, StringComparison.Ordinal);
    }

    private sealed record HealthReportDto(string Status, IReadOnlyList<HealthCheckDto> Checks);

    private sealed record HealthCheckDto(string Name, string Status, string? Description);
}
