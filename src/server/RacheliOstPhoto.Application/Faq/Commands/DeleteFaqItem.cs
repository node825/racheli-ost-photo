using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Faq.Commands;

public sealed record DeleteFaqItemCommand(Guid Id) : IRequest<Result>;

internal sealed class DeleteFaqItemValidator : AbstractValidator<DeleteFaqItemCommand>
{
    public DeleteFaqItemValidator()
    {
        RuleFor(command => command.Id).NotEmpty().WithErrorCode("validation.required");
    }
}

internal sealed class DeleteFaqItemHandler(IFaqItemRepository faqItems, IUnitOfWork unitOfWork) : IRequestHandler<DeleteFaqItemCommand, Result>
{
    public async Task<Result> Handle(DeleteFaqItemCommand request, CancellationToken cancellationToken)
    {
        var item = await faqItems.GetByIdAsync(request.Id, cancellationToken);
        if (item is null)
        {
            return Result.Failure(FaqErrors.NotFound);
        }

        faqItems.Remove(item);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
