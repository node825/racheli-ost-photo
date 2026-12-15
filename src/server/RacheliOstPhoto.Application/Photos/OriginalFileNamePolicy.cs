using System.Text.RegularExpressions;

namespace RacheliOstPhoto.Application.Photos;

/// <summary>
/// Decides whether an uploaded file's name may be stored on the <c>Photo</c> row.
/// Parents name exports after their children ("noa-birthday.jpg"), and a child's name must never reach the
/// database, so only names that look machine-generated are kept: one alphabetic prefix of at most five letters,
/// an optional separator, then digits (in parentheses or split by separators), such as <c>IMG_1234.jpg</c>,
/// <c>DSC00012.JPG</c>, <c>photo (7).png</c> or <c>PXL_20261021_101500.jpg</c>. Everything else is discarded;
/// the photo is then identified by its storage key alone. Dropping too much costs nothing, keeping too much leaks.
/// </summary>
public static partial class OriginalFileNamePolicy
{
    /// <summary>The file name to store (without any client path), or null when it must be dropped.</summary>
    public static string? Keep(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        // Some browsers send a full client path; only the last segment is a file name. Both separators are cut
        // explicitly so the rule behaves the same on Windows and Linux.
        var name = fileName.Trim();
        var lastSeparator = name.LastIndexOfAny(['/', '\\']);
        if (lastSeparator >= 0)
        {
            name = name[(lastSeparator + 1)..];
        }

        var stem = Path.GetFileNameWithoutExtension(name);
        return MachineGeneratedStem().IsMatch(stem) ? name : null;
    }

    [GeneratedRegex(@"^[A-Za-z]{1,5}[ _-]?(?:\(\d{1,12}\)|\d{1,12}(?:[_-]\d{1,12})*)$")]
    private static partial Regex MachineGeneratedStem();
}
