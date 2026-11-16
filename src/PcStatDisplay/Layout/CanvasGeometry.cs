using System.Windows;

namespace PcStatDisplay.Layout;

/// <summary>
/// The 1280×400 surface as one grid of the cell size, inside the margin (by default 10 px at the sides and 6 px at the
/// top and bottom: x 10–1270, y 6–394), with 6 px gaps: cards and separators are both placed on its cells. On Medium
/// cells with the default margin it is 18 × 5 cells of ≈ 64 × 73 px. A bigger margin (Canvas ▸ Margin) leaves a smaller
/// area: fewer or smaller cells.
/// </summary>
public sealed record CanvasGeometry(GridGeometry Grid)
{
    public const double SurfaceW = 1280, SurfaceH = 400, MarginX = 10, MarginY = 6;
    /// <summary>The minimum height of a one-line reading in a horizontal separator (24 px name, value from 28 px).</summary>
    public const double StripH = 48;

    public static readonly Rect SurfaceArea = new(MarginX, MarginY, SurfaceW - 2 * MarginX, SurfaceH - 2 * MarginY);

    /// <summary>The margin chosen in Canvas ▸ Margin, in px on all four sides; null: the default (10 px at the sides, 6 px at the top and bottom).</summary>
    public static int? Margin { get; set; }

    /// <summary>The margins offered in Canvas ▸ Margin (null: the default).</summary>
    public static readonly IReadOnlyList<int?> MarginChoices = [null, 0, 20, 40, 60];

    /// <summary>The margin's menu label.</summary>
    public static string MarginLabel(int? margin) => margin is { } m ? $"{m} px" : "Default (10 px)";

    /// <summary>A saved margin if it's one of <see cref="MarginChoices"/>, else the default.</summary>
    public static int? ValidMargin(int? margin) => MarginChoices.Contains(margin) ? margin : null;

    /// <summary>The area the grid fills with <paramref name="margin"/> (see <see cref="Margin"/>).</summary>
    public static Rect AreaFor(int? margin) =>
        margin is { } m ? new Rect(m, m, SurfaceW - 2 * m, SurfaceH - 2 * m) : SurfaceArea;

    /// <summary>The grid of <paramref name="size"/> cells inside the current <see cref="Margin"/>.</summary>
    public static CanvasGeometry For(CellSize size = CellSize.Medium) => For(size, Margin);

    public static CanvasGeometry For(CellSize size, int? margin) => new(GridGeometry.Fill(AreaFor(margin), size));
}
