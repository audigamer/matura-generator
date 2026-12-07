namespace MaturaGenerator.Models.ViewModels;

public interface IPagedMetadata
{
    int TotalCount { get; }
    int Page { get; }
    int PageSize { get; }
    int TotalPages { get; }
    bool HasPreviousPage { get; }
    bool HasNextPage { get; }
    string? Search { get; }
    int? MinGrade { get; }
    int? MaxGrade { get; }
}

public class ListFilterQuery
{
    public const int DefaultPageSize = 20;

    public string? Search { get; set; }
    public int? MinGrade { get; set; }
    public int? MaxGrade { get; set; }
    public int Page { get; set; } = 1;
}

public class PagedResult<T> : IPagedMetadata
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = ListFilterQuery.DefaultPageSize;
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
    public string? Search { get; init; }
    public int? MinGrade { get; init; }
    public int? MaxGrade { get; init; }
}
