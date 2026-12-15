using FluentValidation;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Models;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Commands;

/// <summary>Sets the sort order of several photos at once, after a drag-and-drop in the admin grid.</summary>
public sealed record ReorderPhotosCommand(IReadOnlyList<SortOrderItem> Items) : IRequest<Result>;

internal sealed class ReorderPhotosValidator : AbstractValidator<ReorderPhotosCommand>
{
    public ReorderPhotosValidator()
    {
        RuleFor(command => command.Items).SetValidator(new SortOrderItemsValidator());
    }
}

internal sealed class ReorderPhotosHandler(IPhotoRepository photos, IUnitOfWork unitOfWork) : IRequestHandler<ReorderPhotosCommand, Result>
{
    public async Task<Result> Handle(ReorderPhotosCommand request, CancellationToken cancellationToken)
    {
        var ids = request.Items.Select(item => item.Id).ToList();
        var found = await photos.GetByIdsAsync(ids, cancellationToken);

        if (found.Count != ids.Count)
        {
            return Result.Failure(PhotoErrors.NotFound);
        }

        var byId = found.ToDictionary(photo => photo.Id);

        foreach (var item in request.Items)
        {
            byId[item.Id].SetSortOrder(item.SortOrder);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
