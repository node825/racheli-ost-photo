using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.SiteSettings;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class SiteSettingsRepository(AppDbContext context) : ISiteSettingsRepository
{
    public Task<SiteSettings?> GetAsync(CancellationToken cancellationToken) =>
        context.SiteSettings.FirstOrDefaultAsync(cancellationToken);

    public void Add(SiteSettings settings) => context.SiteSettings.Add(settings);
}
