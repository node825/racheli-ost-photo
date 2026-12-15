namespace RacheliOstPhoto.Domain.SiteSettings;

/// <summary>There is exactly one settings row; it is created by the seeder.</summary>
public interface ISiteSettingsRepository
{
    Task<SiteSettings?> GetAsync(CancellationToken cancellationToken);

    void Add(SiteSettings settings);
}
