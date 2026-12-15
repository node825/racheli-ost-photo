using RacheliOstPhoto.Application.Common.Models;

namespace RacheliOstPhoto.Api.Http;

/// <summary>Query-string paging and sorting, bound with <c>[AsParameters]</c>: <c>?page=1&amp;pageSize=24&amp;sort=-createdAt</c>.</summary>
public sealed record PagingParams(int? Page, int? PageSize, string? Sort)
{
    public Paging ToPaging() => new(Page ?? 1, PageSize ?? Paging.DefaultPageSize);

    public SortSpec? ToSort() => SortSpec.Parse(Sort);
}
