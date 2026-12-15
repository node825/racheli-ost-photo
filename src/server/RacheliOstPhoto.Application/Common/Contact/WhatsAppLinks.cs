namespace RacheliOstPhoto.Application.Common.Contact;

/// <summary>Builds <c>https://wa.me/972...</c> deep links from Israeli phone numbers as parents type them.</summary>
public static class WhatsAppLinks
{
    private const string IsraelCountryCode = "972";

    public static string For(string phone)
    {
        ArgumentNullException.ThrowIfNull(phone);

        var digits = new string(phone.Where(char.IsAsciiDigit).ToArray());

        if (digits.StartsWith('0'))
        {
            digits = IsraelCountryCode + digits[1..];
        }

        return "https://wa.me/" + digits;
    }
}
