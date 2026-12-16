namespace FreshFruitMS.Application.Common.Models;

public sealed class PaginationParams
{
    public const int MaximumPageSize = 100;

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;

    public int Skip => (Math.Max(PageNumber, 1) - 1) * Math.Clamp(PageSize, 1, MaximumPageSize);
    public int Take => Math.Clamp(PageSize, 1, MaximumPageSize);
}
