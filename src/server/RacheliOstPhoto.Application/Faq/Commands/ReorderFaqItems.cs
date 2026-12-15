using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Faq;

namespace RacheliOstPhoto.Application.Faq.Commands;

public sealed record ReorderFaqItemsCommand(IReadOnlyList<SortOrderItem> Items) : IRequest<Result>;

internal sealed class ReorderFaqItemsValidator : AbstractValidator<ReorderFaqItemsCommand>
{
    public ReorderFaqItemsValidator()
    {
        RuleFor(command => command.Items).SetValidator(new SortOrderItemsValidator());
    }
}

internal sealed class ReorderFaqItemsHandler(IFaqItemRepository faqItems, IUnitOfWork unitOfWork) : IRequestHandler<ReorderFaqItemsCommand, Result>
{
    public async Task<Result> Handle(ReorderFaqItemsCommand request, CancellationToken cancellationToken)
    {
        var all = await faqItems.GetAllAsync(cancellationToken);
        var byId = all.ToDictionary(item => item.Id);

        if (request.Items.Any(item => !byId.ContainsKey(item.Id)))
        {
            return Result.Failure(FaqErrors.NotFound);
        }

        foreach (var item in request.Items)
        {
            byId[item.Id].SetSortOrder(item.SortOrder);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
