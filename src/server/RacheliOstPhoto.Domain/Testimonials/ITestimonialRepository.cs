using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Domain.Testimonials;

public interface ITestimonialRepository : IRepository<Testimonial>
{
    Task<IReadOnlyList<Testimonial>> GetAllAsync(CancellationToken cancellationToken);
}
