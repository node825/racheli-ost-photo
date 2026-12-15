using Microsoft.EntityFrameworkCore;
using RacheliOstPhoto.Application.Common.Dispatcher;
using RacheliOstPhoto.Application.Common.Interfaces;
using RacheliOstPhoto.Domain.Common;

namespace RacheliOstPhoto.Application.Faq.Queries;

/// <summary>Active FAQ items grouped by section for the FAQ page.</summary>
public sealed record GetActiveFaqQuery(Language Language) : IRequest<Result<IReadOnlyList<FaqSectionDto>>>;

internal sealed class GetActiveFaqHandler(IAppDbContext db) : IRequestHandler<GetActiveFaqQuery, Result<IReadOnlyList<FaqSectionDto>>>
{
    public async Task<Result<IReadOnlyList<FaqSectionDto>>> Handle(GetActiveFaqQuery request, CancellationToken cancellationToken)
    {
        var items = await db.FaqItems
            .Where(item => item.IsActive)
            .OrderBy(item => item.SortOrder)
            .ToListAsync(cancellationToken);

        var sections = FaqMappings.GroupBySection(items.Select(item => item.ToDto(request.Language)));
        return Result.Success(sections);
    }
}
