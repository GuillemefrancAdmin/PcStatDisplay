using System.Windows;

namespace PcStatDisplay.Layout;

/// <summary>
/// The former bars (header, footer, vertical bar), kept to read older settings, the default layout and the presets and
/// turn them into separators (<see cref="ToSeparators"/>). The bars took cells of the surface grid and the card grid
/// was what they left:
/// <list type="bullet">
/// <item>header and footer: the top or bottom <see cref="StripRows"/> rows (the fewest rows at least 48 px tall), across
/// every column; a reading covered whole columns;</item>
/// <item>vertical bar: the columns of the smallest card on the left or right, between the header and footer; a reading
/// covered whole rows;</item>
/// <item>the card grid: the remaining columns and rows.</item>
/// </list>
/// </summary>
public sealed record BarLayout(Rect? Header, Rect? Footer, Rect? Side, GridGeometry Grid, GridGeometry Surface, int StripRows)
{
    const double SurfaceW = CanvasGeometry.SurfaceW, SurfaceH = CanvasGeometry.SurfaceH, MarginX = CanvasGeometry.MarginX,
        MarginY = CanvasGeometry.MarginY, StripH = CanvasGeometry.StripH;

    /// <summary>A vertical-bar reading's minimum height, in Medium rows (2: ≈ 133 px, room for a tile).</summary>
    public const int SideSlotRows = 2;

    /// <summary>The whole surface as one grid of <paramref name="size"/> cells (the header's and footer's columns).</summary>
    public static GridGeometry StripGrid(CellSize size) => CanvasGeometry.For(size).Grid;

    /// <summary>The number of columns of the header and footer (and of the surface) on <paramref name="size"/> cells.</summary>
    public static int StripColumns(CellSize size) => StripGrid(size).Columns;

    public static BarLayout For(PanelBars bars, CellSize size = CellSize.Medium)
    {
        var s = StripGrid(size);
        int strip = 1;
        while (strip < s.Rows && s.SpanH(strip) < StripH - 0.5) strip++;
        int top = bars.Header ? strip : 0, bottom = bars.Footer ? s.Rows - strip : s.Rows;
        if (bottom - top < 1)   // never happens on the offered sizes: keep one grid row
            (top, bottom) = (Math.Min(top, s.Rows - 1), Math.Min(top, s.Rows - 1) + 1);
        Rect? header = bars.Header ? s.Rect(0, 0, s.Columns, top) : null;
        Rect? footer = bars.Footer ? s.Rect(0, bottom, s.Columns, s.Rows - bottom) : null;
        int left = 0, right = s.Columns;
        Rect? side = null;
        if (bars.Side != SideBar.None)
        {
            int w = Math.Min(CellScale.MinCard(size).W, s.Columns - 1);
            if (bars.Side == SideBar.Left) { side = s.Rect(0, top, w, bottom - top); left = w; }
            else { side = s.Rect(s.Columns - w, top, w, bottom - top); right = s.Columns - w; }
        }
        var grid = new GridGeometry(s.Rect(left, top, right - left, bottom - top), right - left, bottom - top, size);
        return new BarLayout(header, footer, side, grid, s, strip);
    }

    /// <summary>
    /// The grid the default layout and the presets were written for: Medium cells, with the former 48 px header and footer
    /// strips (and 150 px vertical bar). They are converted from it (<see cref="ToSeparators"/>).
    /// </summary>
    public static GridGeometry AuthoredGrid(PanelBars bars)
    {
        double top = bars.Header ? 52 : MarginY, bottom = bars.Footer ? SurfaceH - 52 : SurfaceH - MarginY;
        double left = MarginX, right = SurfaceW - MarginX;
        if (bars.Side == SideBar.Left) left += 158;
        else if (bars.Side == SideBar.Right) right -= 158;
        return GridGeometry.Fill(new Rect(left, top, right - left, bottom - top));
    }

    public Rect? BarRect(BarKind kind) => kind switch { BarKind.Header => Header, BarKind.Footer => Footer, _ => Side };

    /// <summary>The first row of a strip in <see cref="Surface"/>.</summary>
    int StripRow(BarKind kind) => kind == BarKind.Header ? 0 : Surface.Rows - StripRows;

    /// <summary>The vertical bar's first column and width in <see cref="Surface"/>, and its first row.</summary>
    (int Col, int W, int Row) SideCells()
    {
        var side = Side ?? Rect.Empty;
        int col = side.IsEmpty || side.X < Grid.Area.X ? 0 : Grid.Columns;   // left of the grid, or right after its columns
        return (col, Surface.Columns - Grid.Columns, (int)Math.Round((Grid.Area.Y - Surface.Area.Y) / (Surface.CellH + GridGeometry.Gap)));
    }

    /// <summary>The number of cells along a bar: a strip's columns, the vertical bar's rows.</summary>
    public int Length(BarKind kind) => kind == BarKind.Side ? Grid.Rows : Surface.Columns;

    /// <summary>
    /// Cells <paramref name="start"/> to <paramref name="start"/> + <paramref name="length"/> along a bar, across its full
    /// thickness, in panel coordinates (columns of a strip, rows of the vertical bar).
    /// </summary>
    public Rect ItemRect(BarKind kind, int start, int length)
    {
        if (kind != BarKind.Side) return Surface.Rect(start, StripRow(kind), length, StripRows);
        var (col, w, row) = SideCells();
        return Surface.Rect(col, row + start, w, length);
    }

    /// <summary>The grid cells at position <paramref name="index"/> along a bar (one per row of a strip, one per column of the vertical bar).</summary>
    public IEnumerable<Rect> CellsAt(BarKind kind, int index)
    {
        if (kind != BarKind.Side)
        {
            for (int r = 0; r < StripRows; r++) yield return Surface.Rect(index, StripRow(kind) + r, 1, 1);
            yield break;
        }
        var (col, w, row) = SideCells();
        for (int c = 0; c < w; c++) yield return Surface.Rect(col + c, row + index, 1, 1);
    }

    /// <summary>A bar as a one-row (strip) or one-column (vertical bar) grid of its cells, for resizing its readings.</summary>
    public GridGeometry BarGeometry(BarKind kind)
    {
        int n = Length(kind);
        var r = ItemRect(kind, 0, n);
        return kind == BarKind.Side ? new GridGeometry(r, 1, n, Grid.Size) : new GridGeometry(r, n, 1, Grid.Size);
    }

    /// <summary>
    /// A bar's placeholders, in panel coordinates (empty if the bar is off): one per cell along the bar (a column of a
    /// strip, a row of the vertical bar), across its full thickness.
    /// </summary>
    public IReadOnlyList<Rect> Slots(BarKind kind) =>
        BarRect(kind) is null ? [] : Enumerable.Range(0, Length(kind)).Select(i => ItemRect(kind, i, 1)).ToList();

    /// <summary>
    /// A layout made of cards on the grid <paramref name="from"/> and <paramref name="bars"/>, on the surface grid of
    /// <paramref name="size"/> cells: the cards are converted to the grid the bars would leave (<see cref="CardGrid.ConvertTo"/>)
    /// and moved past them, and each bar that is on becomes a separator at its place with its readings (a horizontal one
    /// for the header and footer, a vertical one for the vertical bar). Each change is reported.
    /// </summary>
    public static CardGrid ToSeparators(CardGrid grid, PanelBars bars, GridGeometry from, CellSize size, Action<string>? warn = null)
    {
        bars = bars.Settle(size, warn);
        var layout = For(bars, size);
        var s = layout.Surface;
        double pitchW = s.CellW + GridGeometry.Gap, pitchH = s.CellH + GridGeometry.Gap;
        int left = (int)Math.Round((layout.Grid.Area.X - s.Area.X) / pitchW), top = (int)Math.Round((layout.Grid.Area.Y - s.Area.Y) / pitchH);
        var cards = new List<GridCard>();
        if (bars.Header)
            cards.Add(new GridCard(Separators.Horizontal, 0, 0, s.Columns, layout.StripRows,
                Inner: bars.ItemsOf(BarKind.Header).Select(r => new GridCard(r.Id, r.Col, 0, r.W, layout.StripRows)).ToList()));
        if (bars.Footer)
            cards.Add(new GridCard(Separators.Horizontal, 0, s.Rows - layout.StripRows, s.Columns, layout.StripRows,
                Inner: bars.ItemsOf(BarKind.Footer).Select(r => new GridCard(r.Id, r.Col, 0, r.W, layout.StripRows)).ToList()));
        if (bars.Side != SideBar.None && layout.Side is { } side)
        {
            int col = (int)Math.Round((side.X - s.Area.X) / pitchW), w = s.Columns - layout.Grid.Columns;
            cards.Add(new GridCard(Separators.Vertical, col, top, w, layout.Grid.Rows,
                Inner: bars.ItemsOf(BarKind.Side).Select(r => new GridCard(r.Id, 0, r.Col, w, r.W)).ToList()));
        }
        var converted = grid.ConvertTo(from, layout.Grid, warn);
        cards.AddRange(converted.Cards.Select(c => c with { Col = c.Col + left, Row = c.Row + top }));
        return new CardGrid(cards.Select(c => c.Inner is { Count: 0 } ? c with { Inner = null } : c).ToList(), s.Columns, s.Rows, size)
            .Normalise(CardCatalog.IsKnown, warn);
    }
}
