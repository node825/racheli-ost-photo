using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Api.Localization;

/// <summary>
/// Display language of a request: <c>?lang=he|en</c> wins, then the first understood <c>Accept-Language</c> value,
/// then Hebrew.
/// </summary>
public static class LanguageResolver
{
    public const string QueryParameterName = "lang";

    public static Language ResolveLanguage(this HttpContext http)
    {
        ArgumentNullException.ThrowIfNull(http);

        if (http.Request.Query.TryGetValue(QueryParameterName, out var values) && TryParse(values.ToString(), out var fromQuery))
        {
            return fromQuery;
        }

        var accepted = http.Request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(header => header.Quality ?? 1.0);

        foreach (var header in accepted)
        {
            if (TryParse(header.Value.Value, out var fromHeader))
            {
                return fromHeader;
            }
        }

        return Language.He;
    }

    /// <summary>Accepts language tags such as <c>he</c>, <c>he-IL</c>, <c>iw</c> (legacy Hebrew), <c>en</c>, <c>en-US</c>.</summary>
    public static bool TryParse(string? value, out Language language)
    {
        var tag = value?.Trim();

        if (tag is { Length: >= 2 })
        {
            var prefix = tag[..2];

            if (prefix.Equals("he", StringComparison.OrdinalIgnoreCase) || prefix.Equals("iw", StringComparison.OrdinalIgnoreCase))
            {
                language = Language.He;
                return true;
            }

            if (prefix.Equals("en", StringComparison.OrdinalIgnoreCase))
            {
                language = Language.En;
                return true;
            }
        }

        language = default;
        return false;
    }
}
