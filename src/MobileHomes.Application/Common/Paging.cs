namespace MobileHomes.Application.Common;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

public static class Paging
{
    public const int PageSize = 50;

    public static int NormalizePage(int? page) => page is null or < 1 ? 1 : page.Value;

    public static IQueryable<T> PageOf<T>(this IQueryable<T> query, int page) =>
        query.Skip((page - 1) * PageSize).Take(PageSize);
}
