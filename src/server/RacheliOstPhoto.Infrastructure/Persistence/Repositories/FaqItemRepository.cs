using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class FaqItemRepository(AppDbContext context) : Repository<FaqItem>(context), IFaqItemRepository
{
    public async Task<IReadOnlyList<FaqItem>> GetAllAsync(CancellationToken cancellationToken) =>
        await Set.OrderBy(item => item.Section).ThenBy(item => item.SortOrder).ToListAsync(cancellationToken);
}
