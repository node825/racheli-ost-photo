using System.ComponentModel.DataAnnotations;

namespace RacheliOstPhoto.Api.Options;

/// <summary>Section <c>Cors</c>: the browser origins allowed to call the API (the Vite dev server in Development).</summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";

    [Required]
    public IList<string> AllowedOrigins { get; } = [];
}
