using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Testimonials.Queries;

public sealed record GetPublishedTestimonialsQuery(Language Language) : IRequest<Result<IReadOnlyList<TestimonialDto>>>;

internal sealed class GetPublishedTestimonialsHandler(IAppDbContext db)
    : IRequestHandler<GetPublishedTestimonialsQuery, Result<IReadOnlyList<TestimonialDto>>>
{
    public async Task<Result<IReadOnlyList<TestimonialDto>>> Handle(GetPublishedTestimonialsQuery request, CancellationToken cancellationToken)
    {
        var testimonials = await db.Testimonials
            .Where(testimonial => testimonial.IsPublished)
            .OrderBy(testimonial => testimonial.SortOrder)
            .ToListAsync(cancellationToken);

        IReadOnlyList<TestimonialDto> dtos = testimonials.Select(testimonial => testimonial.ToDto(request.Language)).ToList();
        return Result.Success(dtos);
    }
}
