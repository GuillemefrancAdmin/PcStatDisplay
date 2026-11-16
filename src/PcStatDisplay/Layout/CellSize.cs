using System.Collections.Concurrent;

namespace PcStatDisplay.Layout;

/// <summary>
/// The grid's cell size (Canvas ▸ Cell size): the minimum cell side, so the size of the free-cell placeholders.
/// <see cref="Medium"/> (62 px, 18 × 5 under a header bar) is the default and the size every cell count in the catalogue,
/// the default layout and the presets is written in (see <see cref="CellScale"/>).
/// </summary>
/// <remarks>Medium is 0, so a default value is always the default size. Saved by <see cref="CellSizes.Key"/>, never by number.</remarks>
public enum CellSize { Medium = 0, ExtraSmall, Small, Large, ExtraLarge }

public static class CellSizes
{
    /// <summary>Every size, smallest first (the menu order).</summary>
    public static readonly IReadOnlyList<CellSize> All =
        [CellSize.ExtraSmall, CellSize.Small, CellSize.Medium, CellSize.Large, CellSize.ExtraLarge];

    /// <summary>The minimum cell width and height, in px: 36, 48, 62, 80, 104.</summary>
    public static double MinSide(this CellSize size) => size switch
    {
        CellSize.ExtraSmall => 36,
        CellSize.Small => 48,
        CellSize.Large => 80,
        CellSize.ExtraLarge => 104,
        _ => 62,
    };

    /// <summary>The menu label.</summary>
    public static string Label(this CellSize size) => size switch
    {
        CellSize.ExtraSmall => "Extra small",
        CellSize.Small => "Small",
        CellSize.Large => "Large",
        CellSize.ExtraLarge => "Extra large",
        _ => "Medium",
    };

    /// <summary>The value saved in panel-settings.json: extraSmall, small, medium, large, extraLarge.</summary>
    public static string Key(this CellSize size) => size switch
    {
        CellSize.ExtraSmall => "extraSmall",
        CellSize.Small => "small",
        CellSize.Large => "large",
        CellSize.ExtraLarge => "extraLarge",
        _ => "medium",
    };

    /// <summary>The size saved as <paramref name="key"/> (case ignored); false for an unknown value.</summary>
    public static bool TryParse(string? key, out CellSize size)
    {
        foreach (var s in All)
            if (string.Equals(s.Key(), key, StringComparison.OrdinalIgnoreCase)) { size = s; return true; }
        size = CellSize.Medium;
        return false;
    }
}

/// <summary>
/// Converts card sizes written in Medium cells (the 2×1 smallest card, variant minimums, default sizes) to another cell
/// size: each width and height becomes the fewest cells spanning at least the same pixels as on Medium, both measured on
/// the reference grid (<see cref="GridGeometry.ReferenceArea"/>). Identity on Medium. Every content so stays at or above its design size.
/// </summary>
public static class CellScale
{
    /// <summary>Spans may come up this much short and still count (rounding of the cell sizes).</summary>
    const double Epsilon = 0.5;

    static readonly ConcurrentDictionary<CellSize, GridGeometry> References = new();

    /// <summary>The reference grid on <paramref name="size"/> cells (<see cref="GridGeometry.ReferenceArea"/>).</summary>
    public static GridGeometry Reference(CellSize size) => size == CellSize.Medium
        ? GridGeometry.Standard
        : References.GetOrAdd(size, s => GridGeometry.Fill(GridGeometry.ReferenceArea, s));

    public static (int W, int H) Cells(CellSize size, int w, int h)
    {
        if (size == CellSize.Medium) return (w, h);
        var std = GridGeometry.Standard;
        var r = Reference(size);
        return (Count(std.SpanW(w), r.CellW), Count(std.SpanH(h), r.CellH));
    }

    public static (int W, int H) Cells(CellSize size, (int W, int H) medium) => Cells(size, medium.W, medium.H);

    /// <summary>The fewest cells of <paramref name="size"/> spanning at least <paramref name="w"/> × <paramref name="h"/> px (on its reference grid).</summary>
    public static (int W, int H) CellsFor(CellSize size, double w, double h)
    {
        var r = Reference(size);
        return (Count(w, r.CellW), Count(h, r.CellH));
    }

    /// <summary>The smallest card on <paramref name="size"/> cells (2×1 on Medium).</summary>
    public static (int W, int H) MinCard(CellSize size) => Cells(size, 2, 1);

    static int Count(double span, double cell)
    {
        int n = 1;
        while (n * cell + (n - 1) * GridGeometry.Gap < span - Epsilon) n++;
        return n;
    }
}
