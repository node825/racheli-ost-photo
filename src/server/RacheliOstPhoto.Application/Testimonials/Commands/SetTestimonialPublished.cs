using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Testimonials.Commands;

public sealed record SetTestimonialPublishedCommand(Guid Id, bool IsPublished, Language Language) : IRequest<Result<TestimonialDto>>;

internal sealed class SetTestimonialPublishedValidator : AbstractValidator<SetTestimonialPublishedCommand>
{
    public SetTestimonialPublishedValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class SetTestimonialPublishedHandler(ITestimonialRepository testimonials, IUnitOfWork unitOfWork)
    : IRequestHandler<SetTestimonialPublishedCommand, Result<TestimonialDto>>
{
    public async Task<Result<TestimonialDto>> Handle(SetTestimonialPublishedCommand request, CancellationToken cancellationToken)
    {
        var testimonial = await testimonials.GetByIdAsync(request.Id, cancellationToken);
        if (testimonial is null)
        {
            return Result.Failure<TestimonialDto>(TestimonialErrors.NotFound);
        }

        testimonial.SetPublished(request.IsPublished);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(testimonial.ToDto(request.Language));
    }
}
