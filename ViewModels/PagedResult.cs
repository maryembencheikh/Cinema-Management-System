namespace tp1.ViewModels;

/// <summary>Une page de résultats + les informations de pagination.</summary>
public class PagedResult<T>
{
    public List<T> Items { get; init; } = new();
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 5;
    public int TotalCount { get; init; }

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
