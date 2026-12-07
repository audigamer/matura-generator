using MaturaGenerator.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace MaturaGenerator.Data;

public static class QueryablePaginationExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        ListFilterQuery filter,
        int pageSize = ListFilterQuery.DefaultPageSize)
    {
        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var page = Math.Clamp(filter.Page, 1, totalPages);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<T>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            Search = filter.Search?.Trim(),
            MinGrade = filter.MinGrade,
            MaxGrade = filter.MaxGrade
        };
    }
}
