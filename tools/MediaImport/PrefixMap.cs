using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace RacheliOstPhoto.MediaImport;

/// <summary>One line of the mapping file: files whose name starts with <see cref="Prefix"/> belong to the category <see cref="Slug"/>.</summary>
public sealed record PrefixMapping(string Prefix, string Slug);

/// <summary>
/// File-name prefix to category slug, loaded from <c>seed/media-import-map.json</c>. The prefixes are
/// Hebrew, which is why they live in a seed file and never in code. Longer prefixes are tried first, so a prefix
/// that extends another one ("studio outdoor" over "studio") wins; anything unmatched goes to the fallback slug.
/// </summary>
public sealed partial class PrefixMap
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly IReadOnlyList<PrefixMapping> _byLengthDescending;

    public PrefixMap(string fallbackSlug, IEnumerable<PrefixMapping> prefixes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fallbackSlug);
        ArgumentNullException.ThrowIfNull(prefixes);

        var list = prefixes.ToList();

        if (list.Any(mapping => string.IsNullOrWhiteSpace(mapping.Prefix) || string.IsNullOrWhiteSpace(mapping.Slug)))
        {
            throw new InvalidDataException("Every prefix mapping needs a non-empty prefix and slug.");
        }

        FallbackSlug = fallbackSlug;
        _byLengthDescending = list.OrderByDescending(mapping => mapping.Prefix.Length).ThenBy(mapping => mapping.Prefix, StringComparer.Ordinal).ToList();
    }

    public string FallbackSlug { get; }

    /// <summary>The mappings in the order they are tried: longest prefix first.</summary>
    public IReadOnlyList<PrefixMapping> Prefixes => _byLengthDescending;

    /// <summary>Reads the mapping file. Throws <see cref="InvalidDataException"/> when the shape is wrong.</summary>
    public static PrefixMap Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        MapFile? file;

        try
        {
            using var stream = File.OpenRead(path);
            file = JsonSerializer.Deserialize<MapFile>(stream, JsonOptions);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"The mapping file {path} is not valid JSON: {exception.Message}", exception);
        }

        if (file is null || string.IsNullOrWhiteSpace(file.FallbackSlug) || file.Prefixes is null)
        {
            throw new InvalidDataException($"The mapping file {path} needs a fallbackSlug and a prefixes array.");
        }

        return new PrefixMap(file.FallbackSlug, file.Prefixes.Select(entry => new PrefixMapping(entry.Prefix ?? string.Empty, entry.Slug ?? string.Empty)));
    }

    /// <summary>The slug for a file name: the longest matching prefix, or the fallback.</summary>
    public string Resolve(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        return Match(fileName)?.Slug ?? FallbackSlug;
    }

    /// <summary>
    /// True for a "numbered category file": a mapped prefix followed only by a number, such as
    /// the Drive exports <c>prefix (12).jpg</c> or <c>prefix 12.jpg</c>. Such a name carries no child's name and
    /// may be stored on the Photo row; any other name goes through the stricter upload policy.
    /// </summary>
    public bool IsNumberedCategoryFile(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var mapping = Match(fileName);
        if (mapping is null)
        {
            return false;
        }

        var stem = Path.GetFileNameWithoutExtension(fileName.Trim());
        var remainder = stem[mapping.Prefix.Length..].Trim();

        return NumberedRemainder().IsMatch(remainder);
    }

    private PrefixMapping? Match(string fileName) =>
        _byLengthDescending.FirstOrDefault(mapping => fileName.StartsWith(mapping.Prefix, StringComparison.OrdinalIgnoreCase));

    [GeneratedRegex(@"^[ _-]?(?:\(\d{1,12}\)|\d{1,12})$")]
    private static partial Regex NumberedRemainder();

    // The JSON shape of seed/media-import-map.json. A "$comment" property is tolerated and ignored.
    private sealed class MapFile
    {
        [JsonPropertyName("fallbackSlug")]
        public string? FallbackSlug { get; set; }

        [JsonPropertyName("prefixes")]
        public List<MapEntry>? Prefixes { get; set; }
    }

    private sealed class MapEntry
    {
        [JsonPropertyName("prefix")]
        public string? Prefix { get; set; }

        [JsonPropertyName("slug")]
        public string? Slug { get; set; }
    }
}
