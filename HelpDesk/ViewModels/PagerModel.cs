namespace HelpDesk.ViewModels;

/// <summary>
/// Model for the shared list pager (Views/Shared/_ListPager.cshtml).
/// Shows at most <see cref="WindowSize"/> consecutive page numbers around the current page,
/// plus the first and last page with an ellipsis when pages are skipped.
/// </summary>
public class PagerModel
{
    public const int WindowSize = 5;

    public int CurrentPage { get; init; } = 1;
    public int TotalPages { get; init; } = 1;
    public string Label { get; init; } = "Pages";

    /// <summary>Builds the URL for a page number. Rendered links also carry data-page for AJAX lists.</summary>
    public Func<int, string?> Href { get; init; } = _ => "#";

    /// <summary>Page numbers to render; null marks an ellipsis gap.</summary>
    public IReadOnlyList<int?> Items()
    {
        var total = Math.Max(1, TotalPages);
        var current = Math.Clamp(CurrentPage, 1, total);
        var start = Math.Max(1, current - WindowSize / 2);
        var end = Math.Min(total, start + WindowSize - 1);
        start = Math.Max(1, end - WindowSize + 1);

        var items = new List<int?>();
        if (start > 1)
        {
            items.Add(1);
            if (start > 2) items.Add(null);
        }
        for (var i = start; i <= end; i++) items.Add(i);
        if (end < total)
        {
            if (end < total - 1) items.Add(null);
            items.Add(total);
        }
        return items;
    }
}
