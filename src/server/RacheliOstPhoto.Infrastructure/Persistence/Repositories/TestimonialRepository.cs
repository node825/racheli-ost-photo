using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Infrastructure.Persistence.Repositories;

internal sealed class TestimonialRepository(AppDbContext context)
    : Repository<Testimonial>(context), ITestimonialRepository
{
    public async Task<IReadOnlyList<Testimonial>> GetAllAsync(CancellationToken cancellationToken) =>
        await Set.OrderBy(testimonial => testimonial.SortOrder).ToListAsync(cancellationToken);
}
