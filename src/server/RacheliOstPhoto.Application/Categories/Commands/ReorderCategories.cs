using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Categories;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Categories.Commands;

public sealed record ReorderCategoriesCommand(IReadOnlyList<SortOrderItem> Items) : IRequest<Result>;

internal sealed class ReorderCategoriesValidator : AbstractValidator<ReorderCategoriesCommand>
{
    public ReorderCategoriesValidator()
    {
        RuleFor(command => command.Items).SetValidator(new SortOrderItemsValidator());
    }
}

internal sealed class ReorderCategoriesHandler(ICategoryRepository categories, IUnitOfWork unitOfWork)
    : IRequestHandler<ReorderCategoriesCommand, Result>
{
    public async Task<Result> Handle(ReorderCategoriesCommand request, CancellationToken cancellationToken)
    {
        var all = await categories.GetAllAsync(cancellationToken);
        var byId = all.ToDictionary(category => category.Id);

        if (request.Items.Any(item => !byId.ContainsKey(item.Id)))
        {
            return Result.Failure(CategoryErrors.NotFound);
        }

        foreach (var item in request.Items)
        {
            byId[item.Id].SetSortOrder(item.SortOrder);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
