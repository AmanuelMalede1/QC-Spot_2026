namespace QC_Spot.Pages;

// The header links, in order. The layout marks the link for the current page with aria-current="page".
public static class SiteNavigation
{
    public static IReadOnlyList<SiteLink> Links { get; } =
    [
        new("Home", "/Index"),
        new("Find parking", "/Parking"),
        new("Cancel", "/Cancel"),
        new("Rate", "/Rate"),
        new("Privacy", "/Privacy")
    ];

    public static bool IsCurrent(SiteLink link, string? currentPage) =>
        string.Equals(link.Page, currentPage, StringComparison.OrdinalIgnoreCase);
}

public sealed record SiteLink(string Title, string Page);
