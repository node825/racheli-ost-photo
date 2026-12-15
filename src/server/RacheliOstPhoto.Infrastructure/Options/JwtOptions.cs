using System.ComponentModel.DataAnnotations;

namespace RacheliOstPhoto.Infrastructure.Options;

/// <summary>Section <c>Jwt</c>. The secret comes from appsettings.Development.json in Development and from an environment variable in Production.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    [MinLength(32, ErrorMessage = "Jwt:Secret must be at least 32 characters.")]
    public string Secret { get; set; } = string.Empty;

    [Required]
    public string Issuer { get; set; } = "racheli-ost-photo";

    [Required]
    public string Audience { get; set; } = "racheli-ost-photo";

    [Range(1, 24 * 7)]
    public int LifetimeHours { get; set; } = 8;
}
