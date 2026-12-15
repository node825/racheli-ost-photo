using System.Globalization;
using System.Text.RegularExpressions;

namespace RacheliOstPhoto.Domain.Common;

/// <summary>
/// Argument guards for entity constructors and methods. Input is validated earlier (FluentValidation in
/// Application), so a failed guard means a bug and throws <see cref="DomainException"/>.
/// </summary>
public static partial class Ensure
{
    /// <summary>Required text: trimmed, non-empty, at most <paramref name="maxLength"/> characters.</summary>
    public static string NotEmpty(string? value, string name, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException($"{name} must not be empty.");
        }

        return BoundedLength(value.Trim(), name, maxLength);
    }

    /// <summary>Optional text that is stored as an empty string when missing.</summary>
    public static string Text(string? value, string name, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? string.Empty : BoundedLength(value.Trim(), name, maxLength);

    /// <summary>Optional text that is stored as null when missing.</summary>
    public static string? OptionalText(string? value, string name, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : BoundedLength(value.Trim(), name, maxLength);

    public static Guid NotEmpty(Guid value, string name) =>
        value == Guid.Empty ? throw new DomainException($"{name} must not be an empty GUID.") : value;

    public static int NotNegative(int value, string name) =>
        value < 0 ? throw new DomainException($"{name} must not be negative.") : value;

    public static int Positive(int value, string name) =>
        value <= 0 ? throw new DomainException($"{name} must be positive.") : value;

    public static long Positive(long value, string name) =>
        value <= 0 ? throw new DomainException($"{name} must be positive.") : value;

    /// <summary>A CSS colour such as <c>#C94C73</c>, normalised to upper case.</summary>
    public static string ColorHex(string? value, string name)
    {
        if (value is null || !ColorHexPattern().IsMatch(value))
        {
            throw new DomainException($"{name} must be a colour in #RRGGBB form.");
        }

        return value.ToUpperInvariant();
    }

    private static string BoundedLength(string value, string name, int maxLength)
    {
        if (value.Length > maxLength)
        {
            var limit = maxLength.ToString(CultureInfo.InvariantCulture);
            throw new DomainException($"{name} must be at most {limit} characters.");
        }

        return value;
    }

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex ColorHexPattern();
}
