using System.Text.Json.Nodes;

namespace RacheliOstPhoto.Api.IntegrationTests;

/// <summary>Small helpers for reading JSON responses without declaring a DTO per test.</summary>
internal static class JsonAssert
{
    public static async Task<JsonNode> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(CancellationToken.None);
        return JsonNode.Parse(text) ?? throw new InvalidOperationException("Response body was not JSON: " + text);
    }

    public static string Str(this JsonNode? node, string property) =>
        Required(node)[property]?.GetValue<string>() ?? throw new InvalidOperationException($"Missing string property '{property}'.");

    public static int Int(this JsonNode? node, string property) =>
        Required(node)[property]?.GetValue<int>() ?? throw new InvalidOperationException($"Missing integer property '{property}'.");

    public static decimal Dec(this JsonNode? node, string property) =>
        Required(node)[property]?.GetValue<decimal>() ?? throw new InvalidOperationException($"Missing number property '{property}'.");

    public static bool Bool(this JsonNode? node, string property) =>
        Required(node)[property]?.GetValue<bool>() ?? throw new InvalidOperationException($"Missing boolean property '{property}'.");

    public static JsonArray Arr(this JsonNode? node, string property) =>
        Required(node)[property]?.AsArray() ?? throw new InvalidOperationException($"Missing array property '{property}'.");

    private static JsonNode Required(JsonNode? node) =>
        node ?? throw new InvalidOperationException("Expected a JSON object but found null.");
}
