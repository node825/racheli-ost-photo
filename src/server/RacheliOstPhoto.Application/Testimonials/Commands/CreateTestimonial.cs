using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Testimonials.Commands;

public sealed record CreateTestimonialCommand(
    string AuthorName,
    string TextHe,
    string TextEn,
    Guid? PhotoId,
    bool IsPublished,
    Language Language) : IRequest<Result<TestimonialDto>>;

internal sealed class CreateTestimonialValidator : AbstractValidator<CreateTestimonialCommand>
{
    public CreateTestimonialValidator()
    {
        RuleFor(command => command.AuthorName).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.AuthorNameMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.TextHe).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.TextMaxLength).WithErrorCode("validation.too_long");
        RuleFor(command => command.TextEn).NotEmpty().WithErrorCode("validation.required").MaximumLength(Testimonial.TextMaxLength).WithErrorCode("validation.too_long");
    }
}

internal sealed class CreateTestimonialHandler(ITestimonialRepository testimonials, IPhotoRepository photos, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateTestimonialCommand, Result<TestimonialDto>>
{
    public async Task<Result<TestimonialDto>> Handle(CreateTestimonialCommand request, CancellationToken cancellationToken)
    {
        if (request.PhotoId is { } photoId && await photos.GetByIdAsync(photoId, cancellationToken) is null)
        {
            return Result.Failure<TestimonialDto>(TestimonialErrors.PhotoNotFound);
        }

        var existing = await testimonials.GetAllAsync(cancellationToken);
        var sortOrder = existing.Count == 0 ? 0 : existing.Max(testimonial => testimonial.SortOrder) + 1;

        var testimonial = Testimonial.Create(request.AuthorName, request.TextHe, request.TextEn, request.PhotoId, sortOrder, request.IsPublished);

        testimonials.Add(testimonial);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(testimonial.ToDto(request.Language));
    }
}
