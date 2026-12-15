using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Testimonials.Commands;

public sealed record UpdateTestimonialCommand(
    Guid Id,
    string AuthorName,
    string TextHe,
    string TextEn,
    Guid? PhotoId,
    int SortOrder,
    Language Language) : IRequest<Result<TestimonialDto>>;

internal sealed class UpdateTestimonialValidator : AbstractValidator<UpdateTestimonialCommand>
{
    public UpdateTestimonialValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
        RuleFor(command => command.AuthorName).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.AuthorNameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.TextHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.TextMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.TextEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.TextMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0).WithErrorCode("validation.out_of_range");
    }
}

internal sealed class UpdateTestimonialHandler(ITestimonialRepository testimonials, IPhotoRepository photos, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateTestimonialCommand, Result<TestimonialDto>>
{
    public async Task<Result<TestimonialDto>> Handle(UpdateTestimonialCommand request, CancellationToken cancellationToken)
    {
        var testimonial = await testimonials.GetByIdAsync(request.Id, cancellationToken);
        if (testimonial is null)
        {
            return Result.Failure<TestimonialDto>(TestimonialErrors.NotFound);
        }

        if (request.PhotoId is { } photoId && await photos.GetByIdAsync(photoId, cancellationToken) is null)
        {
            return Result.Failure<TestimonialDto>(TestimonialErrors.PhotoNotFound);
        }

        testimonial.Update(request.AuthorName, request.TextHe, request.TextEn, request.PhotoId);
        testimonial.SetSortOrder(request.SortOrder);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(testimonial.ToDto(request.Language));
    }
}
