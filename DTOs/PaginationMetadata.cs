namespace MiniMES_API.DTOs;

public sealed class PaginationMetadata
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int PageIndex { get; private set; }
    public int PageSize { get; private set; }
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public bool HasPreviousPage { get; private set; }
    public bool HasNextPage { get; private set; }

    public int GetOffset()
    {
        return (int)Math.Min(((long)PageIndex - 1) * PageSize, int.MaxValue);
    }

    public static PaginationMetadata Create(int totalCount, int requestedPageIndex, int requestedPageSize)
    {
        var pageIndex = Math.Max(requestedPageIndex, 1);
        var pageSize = requestedPageSize <= 0
            ? DefaultPageSize
            : Math.Min(requestedPageSize, MaxPageSize);
        var totalPages = totalCount / pageSize + (totalCount % pageSize == 0 ? 0 : 1);

        return new PaginationMetadata
        {
            PageIndex = pageIndex,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages,
            HasPreviousPage = pageIndex > 1,
            HasNextPage = pageIndex < totalPages
        };
    }
}

