using System.ComponentModel.DataAnnotations;

namespace RacheliOstPhoto.Infrastructure.Options;

/// <summary>Section <c>Seed</c>. Enabled only in Development; the password lives in appsettings.Development.json.</summary>
public sealed class SeedOptions : IValidatableObject
{
    public const string SectionName = "Seed";

    public bool Enabled { get; set; }

    /// <summary>Folder with the seed JSON files, relative to the working directory (the Api project when run with `dotnet run`).</summary>
    [Required]
    public string Folder { get; set; } = "../../../seed";

    [Required]
    [EmailAddress]
    public string AdminEmail { get; set; } = "admin@example.com";

    /// <summary>Required when seeding is enabled; never logged.</summary>
    public string? AdminPassword { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Enabled && (string.IsNullOrWhiteSpace(AdminPassword) || AdminPassword.Length < 8))
        {
            yield return new ValidationResult(
                "Seed:AdminPassword must be at least 8 characters when Seed:Enabled is true.",
                [nameof(AdminPassword)]);
        }
    }
}
