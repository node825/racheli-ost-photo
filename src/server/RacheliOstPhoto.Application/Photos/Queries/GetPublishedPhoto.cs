using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;
using RacheliOstPhoto.Domain.Photos;

namespace RacheliOstPhoto.Application.Photos.Queries;

/// <summary>One published photo by id. Unpublished photos answer "not found" so their existence is never revealed.</summary>
public sealed record GetPublishedPhotoQuery(Guid Id, Language Language) : IRequest<Result<PhotoDto>>;

internal sealed class GetPublishedPhotoHandler(IAppDbContext db) : IRequestHandler<GetPublishedPhotoQuery, Result<PhotoDto>>
{
    public async Task<Result<PhotoDto>> Handle(GetPublishedPhotoQuery request, CancellationToken cancellationToken)
    {
        var photo = await db.Photos
            .FirstOrDefaultAsync(p => p.Id == request.Id && p.IsPublished, cancellationToken);

        return photo is null
            ? Result.Failure<PhotoDto>(PhotoErrors.NotFound)
            : Result.Success(photo.ToDto(request.Language));
    }
}
