using System.Globalization;
using System.Text.RegularExpressions;

namespace RacheliOstPhoto.MediaImport;

/// <summary>
/// The number Racheli's exports carry in their names, used as the photo's <c>SortOrder</c> so the site shows the
/// pictures in the order she numbered them: <c>prefix (7).jpg</c> gives 7, <c>IMG_0042.jpg</c> gives 42.
/// A name without a trailing number has no inherent order and the importer appends it to its category instead.
/// </summary>
public static partial class FileNameSortOrder
{
    public static int? TryGet(string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var stem = Path.GetFileNameWithoutExtension(fileName).Trim();

        var match = NumberInParentheses().Match(stem);
        if (!match.Success)
        {
            match = TrailingDigits().Match(stem);
        }

        // At most nine digits: anything longer is a timestamp or an identifier, not an ordering, and would overflow.
        return match.Success ? int.Parse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture) : null;
    }

    [GeneratedRegex(@"\((\d{1,9})\)$")]
    private static partial Regex NumberInParentheses();

    [GeneratedRegex(@"(?<!\d)(\d{1,9})$")]
    private static partial Regex TrailingDigits();
}
