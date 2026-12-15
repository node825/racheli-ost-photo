using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Testimonials;

namespace RacheliOstPhoto.Application.Testimonials.Commands;

public sealed record DeleteTestimonialCommand(Guid Id) : IRequest<Result>;

internal sealed class DeleteTestimonialValidator : AbstractValidator<DeleteTestimonialCommand>
{
    public DeleteTestimonialValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class DeleteTestimonialHandler(ITestimonialRepository testimonials, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteTestimonialCommand, Result>
{
    public async Task<Result> Handle(DeleteTestimonialCommand request, CancellationToken cancellationToken)
    {
        var testimonial = await testimonials.GetByIdAsync(request.Id, cancellationToken);
        if (testimonial is null)
        {
            return Result.Failure(TestimonialErrors.NotFound);
        }

        testimonials.Remove(testimonial);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
