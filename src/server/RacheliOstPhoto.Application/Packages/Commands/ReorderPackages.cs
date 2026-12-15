using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Packages;

namespace RacheliOstPhoto.Application.Packages.Commands;

public sealed record ReorderPackagesCommand(IReadOnlyList<SortOrderItem> Items) : IRequest<Result>;

internal sealed class ReorderPackagesValidator : AbstractValidator<ReorderPackagesCommand>
{
    public ReorderPackagesValidator()
    {
        RuleFor(command => command.Items).SetValidator(new SortOrderItemsValidator());
    }
}

internal sealed class ReorderPackagesHandler(IPackageRepository packages, IUnitOfWork unitOfWork)
    : IRequestHandler<ReorderPackagesCommand, Result>
{
    public async Task<Result> Handle(ReorderPackagesCommand request, CancellationToken cancellationToken)
    {
        var all = await packages.GetAllAsync(cancellationToken);
        var byId = all.ToDictionary(package => package.Id);

        if (request.Items.Any(item => !byId.ContainsKey(item.Id)))
        {
            return Result.Failure(PackageErrors.NotFound);
        }

        foreach (var item in request.Items)
        {
            byId[item.Id].SetSortOrder(item.SortOrder);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
