namespace ECommerceSaaS.Shared.Models;

public sealed class PagedResult<T>
{
    public const int MinPageSize = 1;

    public const int MaxPageSize = 100;

    public const int DefaultPageSize = 20;

    public IReadOnlyList<T> Items { get; init; } = [];

    public int TotalCount { get; init; }

    public int PageNumber { get; init; }

    public int PageSize { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public static PagedResult<T> Create(IReadOnlyList<T> items, int totalCount, int pageNumber, int pageSize) =>
        new()
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber < 1 ? 1 : pageNumber,
            PageSize = ClampPageSize(pageSize),
        };

    public static int ClampPageSize(int requested)
    {
        if (requested < MinPageSize) return DefaultPageSize;
        return requested > MaxPageSize ? MaxPageSize : requested;
    }
}
