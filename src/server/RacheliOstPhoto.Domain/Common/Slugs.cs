using System.Text.RegularExpressions;

namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// URL slugs for categories and packages: lowercase ASCII letters, digits and single hyphens.
/// A slug never changes after the entity is created, so public URLs stay stable.
/// </summary>
public static partial class Slugs
{
    public const int MaxLength = 60;

    public static bool IsValid(string? value) =>
        value is not null && value.Length <= MaxLength && Pattern().IsMatch(value);

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex Pattern();
}
