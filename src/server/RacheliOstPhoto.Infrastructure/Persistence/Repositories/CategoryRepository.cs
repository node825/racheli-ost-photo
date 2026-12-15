using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Categories;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(AppDbContext context) : Repository<Category>(context), ICategoryRepository
{
    public Task<Category?> GetBySlugAsync(string slug, CancellationToken cancellationToken) =>
        Set.FirstOrDefaultAsync(category => category.Slug == slug, cancellationToken);

    public Task<bool> SlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        Set.AnyAsync(category => category.Slug == slug, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken) =>
        await Set.OrderBy(category => category.SortOrder).ThenBy(category => category.NameEn).ToListAsync(cancellationToken);
}
