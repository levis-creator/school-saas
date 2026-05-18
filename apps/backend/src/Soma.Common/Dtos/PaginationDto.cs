namespace Soma.Common.Dtos;

public sealed record PaginationDto
{
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;

    public int Skip => (Math.Max(1, Page) - 1) * Math.Clamp(PageSize, 1, 200);
    public int Take => Math.Clamp(PageSize, 1, 200);
}
