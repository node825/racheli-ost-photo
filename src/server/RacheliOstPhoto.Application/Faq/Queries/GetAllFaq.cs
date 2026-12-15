using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Faq.Queries;

/// <summary>Every FAQ item for the admin editor, active or not, flat and ordered by section then position.</summary>
public sealed record GetAllFaqQuery(Language Language) : IRequest<Result<IReadOnlyList<FaqItemDto>>>;

internal sealed class GetAllFaqHandler(IAppDbContext db) : IRequestHandler<GetAllFaqQuery, Result<IReadOnlyList<FaqItemDto>>>
{
    public async Task<Result<IReadOnlyList<FaqItemDto>>> Handle(GetAllFaqQuery request, CancellationToken cancellationToken)
    {
        var items = await db.FaqItems
            .OrderBy(item => item.Section)
            .ThenBy(item => item.SortOrder)
            .ToListAsync(cancellationToken);

        IReadOnlyList<FaqItemDto> dtos = items.Select(item => item.ToDto(request.Language)).ToList();
        return Result.Success(dtos);
    }
}
