namespace ProjectPlanner.Contracts;

/// <summary>
/// Envelope paginasi standar untuk endpoint list: <c>{ items, page, pageSize, totalCount, totalPages }</c>.
/// </summary>
/// <typeparam name="T">Item pada halaman; <c>null</c> tidak dipakai pada envelope ini.</typeparam>
public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages)
{
}
