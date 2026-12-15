using System.Text.RegularExpressions;

namespace RacheliOstPhoto.Application.Common.Validation;

/// <summary>
/// Validation patterns shared by the server validators. The client's Zod schemas mirror them exactly
/// ("Validation, one source of truth").
/// </summary>
public static partial class Patterns
{
    /// <summary>Israeli phone numbers: mobile 05x, landline area codes 02-04 and 08-09, optional hyphen, seven digits.</summary>
    public const string IsraeliPhone = @"^0(5\d|[2-4]|[8-9])-?\d{7}$";

    [GeneratedRegex(IsraeliPhone)]
    public static partial Regex IsraeliPhoneRegex();

    /// <summary>International number as digits only, for <c>wa.me</c> links: <c>972534199158</c>.</summary>
    public const string InternationalDigits = @"^\d{10,15}$";

    [GeneratedRegex(InternationalDigits)]
    public static partial Regex InternationalDigitsRegex();
}
