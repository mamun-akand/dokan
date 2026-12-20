namespace ECommerceSaaS.Shared.Models;

public sealed class PageQuery
{
    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = PagedResult<object>.DefaultPageSize;

    public string? Search { get; init; }

    public string? SortBy { get; init; }

    public string? SortDirection { get; init; }

    public int SafePageNumber => PageNumber < 1 ? 1 : PageNumber;

    public int SafePageSize => PagedResult<object>.ClampPageSize(PageSize);

    public int Skip => (SafePageNumber - 1) * SafePageSize;

    public bool IsDescending =>
        string.Equals(SortDirection, "desc", StringComparison.OrdinalIgnoreCase);

    public string ResolveSort(IReadOnlySet<string> allowed, string fallback) =>
        SortBy is not null && allowed.Contains(SortBy) ? SortBy : fallback;
}
