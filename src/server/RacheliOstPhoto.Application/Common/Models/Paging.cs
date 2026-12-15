namespace RacheliOstPhoto.Application.Common.Models;

/// <summary>Page request: <c>?page=1&amp;pageSize=24</c>, page size capped at 100.</summary>
public readonly record struct Paging(int Page = 1, int PageSize = Paging.DefaultPageSize)
{
    public const int DefaultPageSize = 24;
    public const int MaxPageSize = 100;

    public int Skip => (Page - 1) * PageSize;

    /// <summary>Clamps page and size into their valid ranges instead of rejecting the request.</summary>
    public Paging Normalized() =>
        new(Math.Max(1, Page), Math.Clamp(PageSize <= 0 ? DefaultPageSize : PageSize, 1, MaxPageSize));
}

/// <summary>One page of items plus what the client needs to render paging or a "load more" button.</summary>
public sealed record PagedResult<TItem>(IReadOnlyList<TItem> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasMore => Page * PageSize < TotalCount;
}

/// <summary>Sort request: <c>?sort=sortOrder</c> or <c>?sort=-createdAt</c> (leading minus for descending).</summary>
public readonly record struct SortSpec(string Field, bool Descending)
{
    public static SortSpec? Parse(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return null;
        }

        var trimmed = sort.Trim();
        var descending = trimmed[0] == '-';
        var field = descending ? trimmed[1..] : trimmed;

        return field.Length == 0 ? null : new SortSpec(field, descending);
    }
}
