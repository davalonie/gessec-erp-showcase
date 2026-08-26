namespace Centralita.Shared.Pagination;

public static class Pagination
{
    public const int DefaultPageSize = 20;
    public const int MinimumPageSize = 5;
    public const int MaximumPageSize = 100;

    public static int ClampPageSize(int value) =>
        Math.Clamp(value, MinimumPageSize, MaximumPageSize);
}

public sealed class PageResponse<T>
{
    public List<T> Content { get; set; } = [];
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public int Number { get; set; }
    public int Size { get; set; }
}
