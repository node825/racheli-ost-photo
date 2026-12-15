using System.Net;
using System.Text.Json.Nodes;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>Small request helpers shared by the admin endpoint tests, so each test reads as a list of HTTP calls.</summary>
internal static class ApiClientExtensions
{
    /// <summary>GETs a JSON array and asserts the call succeeded.</summary>
    public static async Task<JsonArray> GetArrayAsync(this HttpClient client, Uri uri)
    {
        using var response = await client.GetAsync(uri, CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await JsonAssert.ReadAsync(response)).AsArray();
    }

    /// <summary>GETs a paged list and returns the ids of its items.</summary>
    public static async Task<string[]> GetPageIdsAsync(this HttpClient client, string pathAndQuery)
    {
        using var response = await client.GetAsync(new Uri(pathAndQuery, UriKind.Relative), CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await JsonAssert.ReadAsync(response)).Arr("items").Select(item => item.Str("id")).ToArray();
    }

    /// <summary>The id of a seeded category, read through the public by-slug endpoint (no token needed).</summary>
    public static async Task<string> GetCategoryIdAsync(this HttpClient client, string slug)
    {
        using var response = await client.GetAsync(new Uri($"/api/v1/categories/{slug}", UriKind.Relative), CancellationToken.None);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await JsonAssert.ReadAsync(response)).Str("id");
    }
}
