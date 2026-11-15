using System.Windows;

namespace PcStatDisplay.Layout;

/// <summary>
/// The 1280×400 surface as one grid of the cell size (x 10–1270, y 6–394, 6 px gaps): cards and separators are both
/// placed on its cells. On Medium cells it is 18 × 5 cells of ≈ 64 × 73 px.
/// </summary>
public sealed record CanvasGeometry(GridGeometry Grid)
{
    public const double SurfaceW = 1280, SurfaceH = 400, MarginX = 10, MarginY = 6;
    /// <summary>The minimum height of a one-line reading in a horizontal separator (24 px name, value from 28 px).</summary>
    public const double StripH = 48;

    public static readonly Rect SurfaceArea = new(MarginX, MarginY, SurfaceW - 2 * MarginX, SurfaceH - 2 * MarginY);

    public static CanvasGeometry For(CellSize size = CellSize.Medium) => new(GridGeometry.Fill(SurfaceArea, size));
}
