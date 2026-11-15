using System.Windows;

namespace PcStatDisplay.Layout;

/// <summary>
/// Where a grid's cells and cards are on the panel: <see cref="Columns"/> × <see cref="Rows"/> nearly square cells (at
/// least <see cref="CellSizes.MinSide"/> of <see cref="Size"/>, 62 × 62 px on Medium) filling <see cref="Area"/>, 6 px
/// apart. A card spanning several cells also covers the gaps between them; the smallest card is <see cref="MinCard"/>
/// (2×1 on Medium: a reading needs ~130 px of width to stay readable).
/// <see cref="Standard"/> is the 18 × 5 Medium grid under a header bar (x 10–1270, y 52–394, cells ≈ 64 × 64).
/// </summary>
public sealed class GridGeometry
{
    public const double Gap = 6;
    /// <summary>The grid a <see cref="CardGrid"/> assumes until it is fitted to the bars (the header-bar grid).</summary>
    public const int DefaultColumns = 18, DefaultRows = 5;

    public Rect Area { get; }
    public int Columns { get; }
    public int Rows { get; }
    public double CellW { get; }
    public double CellH { get; }
    /// <summary>The cell size the grid was made for (decides <see cref="MinCard"/> and the variants' cell counts).</summary>
    public CellSize Size { get; }

    /// <summary>The smallest card, in cells (2×1 on Medium).</summary>
    public (int W, int H) MinCard => CellScale.MinCard(Size);

    public GridGeometry(Rect area, int columns, int rows, CellSize size = CellSize.Medium)
    {
        Area = area;
        Size = size;
        Columns = Math.Max(1, columns);
        Rows = Math.Max(1, rows);
        CellW = (area.Width - Gap * (Columns - 1)) / Columns;
        CellH = (area.Height - Gap * (Rows - 1)) / Rows;
    }

    /// <summary>A grid filling <paramref name="area"/> with as many cells as fit at the minimum size of <paramref name="size"/>.</summary>
    public static GridGeometry Fill(Rect area, CellSize size = CellSize.Medium) => new(area,
        Math.Max(1, (int)Math.Floor((area.Width + Gap) / (size.MinSide() + Gap))),
        Math.Max(1, (int)Math.Floor((area.Height + Gap) / (size.MinSide() + Gap))), size);

    /// <summary>
    /// The area every card size is designed and converted in: the grid under the former 48 px header bar (x 10–1270,
    /// y 52–394). Fixed, whatever the bars look like now.
    /// </summary>
    public static readonly Rect ReferenceArea = new(10, 52, 1260, 342);

    /// <summary>The reference grid on Medium cells: 18 × 5 cells of ≈ 64.3 × 63.6 px (see <see cref="ReferenceArea"/>).</summary>
    public static readonly GridGeometry Standard = Fill(ReferenceArea);

    public double SpanW(int w) => w * CellW + (w - 1) * Gap;
    public double SpanH(int h) => h * CellH + (h - 1) * Gap;

    /// <summary>A card's rectangle in panel coordinates.</summary>
    public Rect Rect(int col, int row, int w, int h) =>
        new(Area.X + col * (CellW + Gap), Area.Y + row * (CellH + Gap), SpanW(w), SpanH(h));

    public Rect Rect(GridCard c) => Rect(c.Col, c.Row, c.W, c.H);

    /// <summary>The rectangle of cell (i, j) of a card, relative to the card's top-left corner.</summary>
    public Rect CellInCard(int i, int j) => new(i * (CellW + Gap), j * (CellH + Gap), CellW, CellH);

    /// <summary>
    /// The card after dragging its <paramref name="edge"/> grip to panel point <paramref name="p"/>: each moved edge
    /// snaps to the nearest cell line, clamped to the grid, and the card never gets smaller than <see cref="MinCard"/>. Moving the left or
    /// top edge also moves the card's top-left corner. Content and placeholders are kept.
    /// </summary>
    public GridCard Resize(GridCard c, ResizeEdge edge, Point p, (int W, int H)? min = null)
    {
        int Line(double v, double origin, double cell, int count) =>
            Math.Clamp((int)Math.Floor((v - origin + Gap / 2) / (cell + Gap) + 0.5), 0, count);
        int left = c.Col, right = c.Col + c.W, top = c.Row, bottom = c.Row + c.H;
        var (minW, minH) = min ?? MinCard;
        if (edge.HasFlag(ResizeEdge.Left)) left = Math.Min(Line(p.X, Area.X, CellW, Columns), right - minW);
        if (edge.HasFlag(ResizeEdge.Right)) right = Math.Max(Line(p.X, Area.X, CellW, Columns), left + minW);
        if (edge.HasFlag(ResizeEdge.Top)) top = Math.Min(Line(p.Y, Area.Y, CellH, Rows), bottom - minH);
        if (edge.HasFlag(ResizeEdge.Bottom)) bottom = Math.Max(Line(p.Y, Area.Y, CellH, Rows), top + minH);
        left = Math.Max(0, left);
        top = Math.Max(0, top);
        right = Math.Min(Columns, right);
        bottom = Math.Min(Rows, bottom);
        return c with { Col = left, Row = top, W = right - left, H = bottom - top };
    }

    /// <summary>The cell under a panel point, clamped to the grid.</summary>
    public (int Col, int Row) CellAt(Point p) => (
        Math.Clamp((int)Math.Floor((p.X - Area.X + Gap / 2) / (CellW + Gap)), 0, Columns - 1),
        Math.Clamp((int)Math.Floor((p.Y - Area.Y + Gap / 2) / (CellH + Gap)), 0, Rows - 1));
}
