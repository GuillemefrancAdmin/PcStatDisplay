using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using PcStatDisplay.Controls;
using PcStatDisplay.Layout;
using PcStatDisplay.Theme;

namespace PcStatDisplay;

/// <summary>
/// The 1280×400 panel: the bars that are on and the cards of a <see cref="CardGrid"/> in the rest of the surface,
/// built by <see cref="Apply"/>, with a notice banner on top (XAML). Starts with the default layout (header bar and
/// default cards), locked, as `--render` and the designer show it. While unlocked, free cells and empty bar
/// placeholders show as dashed outlines and cards can be
/// dragged to another place on the grid (a preview outline snaps to the cells; the drop is refused when the card
/// wouldn't fit). DataContext: MainViewModel.
/// </summary>
public partial class PanelView : UserControl
{
    public PanelView()
    {
        InitializeComponent();
        Apply(CardGrid.Default, locked: true);
        // the button-up of the right click that cancelled the zone tool opens no menu
        PreviewMouseRightButtonUp += (_, e) => { if (_swallowRightUp) { _swallowRightUp = false; e.Handled = true; } };
    }

    public CardGrid Grid { get; private set; } = CardGrid.Default;
    public CanvasGeometry Geometry { get; private set; } = CanvasGeometry.For();
    public bool Locked { get; private set; } = true;

    /// <summary>The cards and separators, in grid order.</summary>
    public IEnumerable<CardView> Cards => CardsHost.Children.OfType<CardView>();
    /// <summary>The separators, in grid order.</summary>
    public IEnumerable<CardView> SeparatorViews => Cards.Where(c => c.Card.IsSeparator);
    public IEnumerable<FreeCell> FreeCells => CardsHost.Children.OfType<FreeCell>();

    Action<int, int, int>? _onMove;
    Action<int, GridCard>? _onResize;
    Action<int, int, GridCard>? _onInnerResize;
    Action<int, GridLine>? _onLine;
    readonly Rectangle _preview = new()
    {
        StrokeThickness = 3, RadiusX = 14, RadiusY = 14, IsHitTestVisible = false, Visibility = Visibility.Collapsed,
        StrokeDashArray = [3, 2],
    };

    /// <summary>
    /// Rebuilds the cards and separators of <paramref name="grid"/> on the surface grid of its cell size (cards that no
    /// longer fit are shrunk or left out). Every card, separator, free cell and placeholder
    /// carries its <see cref="CanvasTarget"/> in <c>Tag</c>, for the Canvas menu. While unlocked, a card dropped where it
    /// fits is reported to <paramref name="onMove"/> (index, column, row), and every card gets resize grips on its edges
    /// and corners; a resize that fits is reported to <paramref name="onResize"/> (index, new card). Readings placed
    /// inside a CPU / GPU card get grips too; their resizes are reported to <paramref name="onInnerResize"/> (card index,
    /// reading index, new card-relative rectangle); in a separator they get grips on their two ends only. The grid's
    /// <see cref="CardGrid.CellSize"/> sets the cell size.
    /// </summary>
    public void Apply(CardGrid grid, bool locked, Action<int, int, int>? onMove = null,
        Action<int, GridCard>? onResize = null, Action<int, int, GridCard>? onInnerResize = null, Action<int, GridLine>? onLine = null)
    {
        _onResize = onResize;
        _onInnerResize = onInnerResize;
        _onLine = onLine;
        Geometry = CanvasGeometry.For(grid.CellSize);
        var g = Geometry.Grid;
        Grid = grid.WithBounds(g);
        grid = Grid;
        Locked = locked;
        _onMove = onMove;
        CardsHost.Children.Clear();
        if (!locked)
            foreach (var (col, row) in grid.FreeCells())
            {
                var rect = g.Rect(col, row, 1, 1);
                var cell = new FreeCell { Width = rect.Width, Height = rect.Height, Tag = new CanvasTarget.Cell(col, row) };
                Place(cell, rect);
            }
        for (int i = 0; i < grid.Cards.Count; i++)
        {
            var card = new CardView(grid.Cards[i], i, g, locked);
            if (!locked)
            {
                card.Focusable = true;
                card.MouseLeftButtonDown += OnCardDown;
                card.MouseMove += OnCardMove;
                card.MouseLeftButtonUp += OnCardUp;
                card.LostMouseCapture += (_, _) => EndDrag();
                card.KeyDown += (_, e) => { if (e.Key == Key.Escape) { EndDrag(); e.Handled = true; } };
            }
            Place(card, g.Rect(grid.Cards[i]));
            if (locked || card.IsZone) continue;   // a zone card is never resized: it is as big as its cards
            // the placed readings' grips first: the card's own grips stay on top along its outer edges
            var inner = InnerGeometry(card);
            if (card.Card.IsSeparator)
            {
                var ends = card.Card.IsHorizontal ? ResizeEdge.Left | ResizeEdge.Right : ResizeEdge.Top | ResizeEdge.Bottom;
                for (int k = 0; k < card.ReadingRects.Count; k++) AddGrips(card, inner.Rect(card.Card.Inner![k]), k, ends);
            }
            else
                for (int k = 0; k < card.InnerViews.Count; k++) AddGrips(card, inner.Rect(card.Card.Inner![k]), k);
            AddGrips(card, g.Rect(grid.Cards[i]));
        }
        var lines = grid.Lines ?? [];
        for (int i = 0; i < lines.Count; i++) AddLine(i, lines[i], locked);
        if (locked) CancelZoneMode();   // locking ends the zone tool
        else if (_onZone is not null) AddZoneCatcher();
        CardsHost.Children.Add(_preview);
    }

    // --- the zone tool: trace a rectangle of cells (unlocked) ---

    Action<(int Col, int Row, int W, int H)>? _onZone;
    Rectangle? _zoneCatcher;
    bool _swallowRightUp;
    (int Col, int Row)? _zoneStart;
    (int Col, int Row, int W, int H)? _zoneCells;

    /// <summary>True while the zone tool is on (see <see cref="BeginZoneMode"/>).</summary>
    public bool InZoneMode => _onZone is not null;

    /// <summary>The traced cells while the zone tool is dragging (null otherwise); for tests.</summary>
    internal (int Col, int Row, int W, int H)? ZoneCells => _zoneCells;

    /// <summary>
    /// Turns the zone tool on (unlocked only): a cross cursor over the whole grid, and a press-drag traces a rectangle
    /// snapped to the cells, previewed grown to the whole cards it touches (<see cref="CardGrid.ZoneFor"/>). On release
    /// the traced cells are reported to <paramref name="onZone"/> and the tool ends; Escape, a right click or locking
    /// ends it with nothing reported.
    /// </summary>
    public void BeginZoneMode(Action<(int Col, int Row, int W, int H)> onZone)
    {
        if (Locked) return;
        CancelZoneMode();
        _onZone = onZone;
        AddZoneCatcher();
    }

    /// <summary>Ends the zone tool without reporting anything.</summary>
    public void CancelZoneMode()
    {
        _onZone = null;
        _zoneStart = null;
        _zoneCells = null;
        _preview.Visibility = Visibility.Collapsed;
        if (_zoneCatcher is not null)
        {
            if (_zoneCatcher.IsMouseCaptured) _zoneCatcher.ReleaseMouseCapture();
            CardsHost.Children.Remove(_zoneCatcher);
            _zoneCatcher = null;
        }
    }

    void AddZoneCatcher()
    {
        if (_zoneCatcher is not null) CardsHost.Children.Remove(_zoneCatcher);
        var catcher = new Rectangle
        {
            Width = CanvasGeometry.SurfaceW, Height = CanvasGeometry.SurfaceH, Fill = Brushes.Transparent,
            Cursor = Cursors.Cross, Focusable = true,
        };
        catcher.MouseLeftButtonDown += (_, e) =>
        {
            e.Handled = true;   // the window would otherwise move the panel
            var cell = Geometry.Grid.CellAt(e.GetPosition(CardsHost));
            ZoneDragFrom(cell.Col, cell.Row);
            catcher.Focus();
            catcher.CaptureMouse();
        };
        catcher.MouseMove += (_, e) =>
        {
            if (_zoneStart is null || e.LeftButton != MouseButtonState.Pressed) return;
            var cell = Geometry.Grid.CellAt(e.GetPosition(CardsHost));
            ZoneDragTo(cell.Col, cell.Row);
        };
        catcher.MouseLeftButtonUp += (_, e) => { if (_zoneStart is null) return; e.Handled = true; DropZone(); };
        catcher.MouseRightButtonDown += (_, e) => { e.Handled = true; _swallowRightUp = true; CancelZoneMode(); };
        catcher.KeyDown += (_, e) => { if (e.Key == Key.Escape) { CancelZoneMode(); e.Handled = true; } };
        Canvas.SetLeft(catcher, 0);
        Canvas.SetTop(catcher, 0);
        // under the drag preview, over everything else
        int at = CardsHost.Children.IndexOf(_preview);
        if (at >= 0) CardsHost.Children.Insert(at, catcher); else CardsHost.Children.Add(catcher);
        _zoneCatcher = catcher;
        catcher.Focus();
    }

    /// <summary>Starts tracing a zone at a cell, as a press there would.</summary>
    internal void ZoneDragFrom(int col, int row)
    {
        if (_onZone is null) return;
        _zoneStart = Clamp(col, row);
        ZoneDragTo(col, row);
    }

    /// <summary>Extends the traced zone to a cell: the preview shows it grown to whole cards (accent), red when it holds no card.</summary>
    internal void ZoneDragTo(int col, int row)
    {
        if (_zoneStart is not { } a) return;
        var b = Clamp(col, row);
        var cells = (Col: Math.Min(a.Col, b.Col), Row: Math.Min(a.Row, b.Row), W: Math.Abs(a.Col - b.Col) + 1, H: Math.Abs(a.Row - b.Row) + 1);
        _zoneCells = cells;
        var grown = Grid.ZoneFor(cells.Col, cells.Row, cells.W, cells.H);
        var shown = grown ?? cells;
        var r = Geometry.Grid.Rect(shown.Col, shown.Row, shown.W, shown.H);
        Canvas.SetLeft(_preview, r.X);
        Canvas.SetTop(_preview, r.Y);
        _preview.Width = r.Width;
        _preview.Height = r.Height;
        _preview.Stroke = new SolidColorBrush(grown is null ? Palette.Hot : Palette.Cpu);
        _preview.Visibility = Visibility.Visible;
    }

    /// <summary>Ends the trace: reports the traced cells and turns the zone tool off.</summary>
    internal void DropZone()
    {
        var cells = _zoneCells;
        var report = _onZone;
        CancelZoneMode();
        if (cells is { } c) report?.Invoke(c);
    }

    (int Col, int Row) Clamp(int col, int row) =>
        (Math.Clamp(col, 0, Geometry.Grid.Columns - 1), Math.Clamp(row, 0, Geometry.Grid.Rows - 1));

    // --- lines: separators in the gaps between cells (moved and resized while unlocked) ---

    /// <summary>A line's drawn rectangle (3 px thick, centred in its gap), ending at its own length or a joined crossing.</summary>
    public Rect LineRect(GridLine l)
    {
        var lines = Grid.Lines ?? [];
        int index = -1;
        for (int i = 0; i < lines.Count; i++)
            if (lines[i] == l) { index = i; break; }
        return LineRect(l, index, lines);
    }

    Rect LineRect(GridLine l, int index, IReadOnlyList<GridLine> lines)
    {
        var g = Geometry.Grid;
        bool joinsCrossing = lines.Where((other, i) => i != index).Any(other => l.End == other.Line && l.Intersects(other));
        if (l.Horizontal)
        {
            double pitch = g.CellW + GridGeometry.Gap;
            double x = g.Area.X + l.Start * pitch, y = g.Area.Y + l.Line * (g.CellH + GridGeometry.Gap) - GridGeometry.Gap / 2;
            double right = joinsCrossing ? g.Area.X + l.End * pitch - GridGeometry.Gap / 2 : x + g.SpanW(l.Length);
            return new Rect(x, y - 1.5, right - x, 3);
        }
        double rowPitch = g.CellH + GridGeometry.Gap;
        double cx = g.Area.X + l.Line * (g.CellW + GridGeometry.Gap) - GridGeometry.Gap / 2, cy = g.Area.Y + l.Start * rowPitch;
        double bottom = joinsCrossing ? g.Area.Y + l.End * rowPitch - GridGeometry.Gap / 2 : cy + g.SpanH(l.Length);
        return new Rect(cx - 1.5, cy, 3, bottom - cy);
    }

    /// <summary>The lines as drawn, in <see cref="CardGrid.Lines"/> order.</summary>
    public IEnumerable<Rectangle> LineViews => CardsHost.Children.OfType<Rectangle>().Where(r => r.Tag is LineMark);

    /// <summary>The parts of the lines that take the mouse (while unlocked).</summary>
    public IEnumerable<Rectangle> LineGrips => CardsHost.Children.OfType<Rectangle>().Where(r => r.Tag is CanvasTarget.Line);

    sealed record LineMark(int Index);

    /// <summary>What dragging a line does: move it, or move one of its ends.</summary>
    public enum LineDrag { Move, Start, End }

    void AddLine(int index, GridLine l, bool locked)
    {
        var r = LineRect(l, index, Grid.Lines ?? []);
        var stops = new GradientStopCollection
        {
            new(Colors.Transparent, 0), new(Palette.Cpu, 0.17), new(Palette.Gpu1, 0.5), new(Palette.Gpu2, 0.83), new(Colors.Transparent, 1),
        };
        Place(new Rectangle
        {
            Width = r.Width, Height = r.Height, Opacity = 0.9, IsHitTestVisible = false, Tag = new LineMark(index),
            Fill = new LinearGradientBrush(stops, new Point(0, 0), l.Horizontal ? new Point(1, 0) : new Point(0, 1)),
        }, r);
        if (locked) return;
        // a wider, invisible strip takes the mouse: the middle moves the line, the ends (12 px) resize it
        double pad = (GridGeometry.Gap + 6 - 3) / 2, end = Math.Min(12, (l.Horizontal ? r.Width : r.Height) / 3);
        var hit = l.Horizontal ? new Rect(r.X, r.Y - pad, r.Width, r.Height + 2 * pad) : new Rect(r.X - pad, r.Y, r.Width + 2 * pad, r.Height);
        (LineDrag Mode, Rect Zone, Cursor Cursor)[] zones = l.Horizontal
            ? [(LineDrag.Move, new(hit.X + end, hit.Y, hit.Width - 2 * end, hit.Height), Cursors.SizeAll),
               (LineDrag.Start, new(hit.X, hit.Y, end, hit.Height), Cursors.SizeWE), (LineDrag.End, new(hit.Right - end, hit.Y, end, hit.Height), Cursors.SizeWE)]
            : [(LineDrag.Move, new(hit.X, hit.Y + end, hit.Width, hit.Height - 2 * end), Cursors.SizeAll),
               (LineDrag.Start, new(hit.X, hit.Y, hit.Width, end), Cursors.SizeNS), (LineDrag.End, new(hit.X, hit.Bottom - end, hit.Width, end), Cursors.SizeNS)];
        foreach (var (mode, zone, cursor) in zones)
        {
            var grip = new Rectangle
            {
                Width = Math.Max(1, zone.Width), Height = Math.Max(1, zone.Height), Fill = Brushes.Transparent, Cursor = cursor,
                Focusable = true, Tag = new CanvasTarget.Line(index),
                ToolTip = mode == LineDrag.Move ? "Drag to move separator" : "Drag to resize separator",
            };
            var m = mode;
            grip.MouseLeftButtonDown += (_, e) =>
            {
                e.Handled = true;   // the window doesn't move
                BeginLineDrag(index, m, e.GetPosition(CardsHost));
                grip.Focus();
                grip.CaptureMouse();
            };
            grip.MouseMove += (_, e) => { if (_lineDrag is not null && e.LeftButton == MouseButtonState.Pressed) LineDragTo(e.GetPosition(CardsHost)); };
            grip.MouseLeftButtonUp += (_, e) => { if (_lineDrag is null) return; e.Handled = true; DropLine(); };
            grip.LostMouseCapture += (_, _) => EndLineDrag();
            grip.KeyDown += (_, e) => { if (e.Key == Key.Escape) { EndLineDrag(); e.Handled = true; } };
            Place(grip, zone);
        }
    }

    (int Index, LineDrag Mode, Point From)? _lineDrag;
    GridLine? _lineCandidate;

    /// <summary>Starts moving line <paramref name="index"/> (or resizing it from one end), as a press at <paramref name="at"/> would.</summary>
    internal void BeginLineDrag(int index, LineDrag mode, Point at)
    {
        _lineDrag = (index, mode, at);
        _lineCandidate = null;
    }

    /// <summary>Moves the dragged line (or end) to a panel point: it snaps to the gaps and cell edges; the outline shows where it goes.</summary>
    internal void LineDragTo(Point p)
    {
        if (_lineDrag is not { } d || Grid.Lines is not { } lines || d.Index >= lines.Count) return;
        var l = lines[d.Index];
        var g = Geometry.Grid;
        double pw = g.CellW + GridGeometry.Gap, ph = g.CellH + GridGeometry.Gap;
        int along = l.Horizontal ? g.Columns : g.Rows;
        double pos = l.Horizontal ? p.X - g.Area.X : p.Y - g.Area.Y, pitch = l.Horizontal ? pw : ph;
        GridLine c;
        if (d.Mode == LineDrag.Move)
        {
            double across = l.Horizontal ? p.Y - g.Area.Y : p.X - g.Area.X;
            int line = Math.Clamp((int)Math.Round((across + GridGeometry.Gap / 2) / (l.Horizontal ? ph : pw)), 1, (l.Horizontal ? g.Rows : g.Columns) - 1);
            int shift = (int)Math.Round((l.Horizontal ? p.X - d.From.X : p.Y - d.From.Y) / pitch);
            c = l with { Line = line, Start = Math.Clamp(l.Start + shift, 0, along - l.Length) };
        }
        else if (d.Mode == LineDrag.Start)
        {
            int s = Math.Clamp((int)Math.Round(pos / pitch), 0, l.End - 1);
            c = l with { Start = s, Length = l.End - s };
        }
        else
        {
            int e = Math.Clamp((int)Math.Round((pos + GridGeometry.Gap) / pitch), l.Start + 1, along);
            c = l with { Length = e - l.Start };
        }
        _lineCandidate = c;
        var r = LineRect(c, d.Index, lines);
        r.Inflate(3, 3);
        Canvas.SetLeft(_preview, r.X);
        Canvas.SetTop(_preview, r.Y);
        _preview.Width = r.Width;
        _preview.Height = r.Height;
        _preview.Stroke = new SolidColorBrush(Palette.Muted);
        _preview.Visibility = Visibility.Visible;
    }

    /// <summary>Ends a line drag: applies the outlined place if it changed.</summary>
    internal void DropLine()
    {
        var d = _lineDrag;
        var c = _lineCandidate;
        EndLineDrag();
        if (d is not { } at || c is null || Grid.Lines is not { } lines || at.Index >= lines.Count || c == lines[at.Index]) return;
        if (c.Fits(Grid.Columns, Grid.Rows)) _onLine?.Invoke(at.Index, c);
    }

    void EndLineDrag()
    {
        _lineDrag = null;
        _lineCandidate = null;
        _preview.Visibility = Visibility.Collapsed;
        if (Mouse.Captured is Rectangle { Tag: CanvasTarget.Line } grip) grip.ReleaseMouseCapture();
    }

    // --- resizing a card from its edges and corners (unlocked) ---

    const double EdgeGrip = 8, CornerGrip = 16;

    /// <summary>The resize grips placed over each card: edges (8 px) and corners (16 × 16 px), with a corner mark.</summary>
    public IEnumerable<FrameworkElement> Grips => CardsHost.Children.OfType<FrameworkElement>().Where(e => e.Tag is ResizeGrip);

    /// <summary>A grip of a card, or of reading <see cref="Inner"/> placed in it (−1: the card itself).</summary>
    sealed record ResizeGrip(CardView Card, ResizeEdge Edge, int Inner = -1);

    /// <summary>The card's own cells as a grid (for readings placed inside it): same cells as the canvas.</summary>
    GridGeometry InnerGeometry(CardView card) => new(Geometry.Grid.Rect(card.Card), card.Card.W, card.Card.H, Geometry.Grid.Size);

    void AddGrips(CardView card, Rect r, int inner = -1, ResizeEdge allowed = ResizeEdge.Left | ResizeEdge.Right | ResizeEdge.Top | ResizeEdge.Bottom)
    {
        // the mark in the bottom-right corner: two short diagonal lines
        var mark = new Path
        {
            Data = System.Windows.Media.Geometry.Parse("M 10,0 L 0,10 M 10,5 L 5,10"), Stroke = new SolidColorBrush(Palette.Muted), StrokeThickness = 1.5,
            IsHitTestVisible = false, Opacity = 0.8,
        };
        Place(mark, new Rect(r.Right - 14, r.Bottom - 14, 10, 10));

        (ResizeEdge Edge, Rect Zone, Cursor Cursor)[] zones =
        [
            (ResizeEdge.Left, new(r.X, r.Y + CornerGrip, EdgeGrip, Math.Max(0, r.Height - 2 * CornerGrip)), Cursors.SizeWE),
            (ResizeEdge.Right, new(r.Right - EdgeGrip, r.Y + CornerGrip, EdgeGrip, Math.Max(0, r.Height - 2 * CornerGrip)), Cursors.SizeWE),
            (ResizeEdge.Top, new(r.X + CornerGrip, r.Y, Math.Max(0, r.Width - 2 * CornerGrip), EdgeGrip), Cursors.SizeNS),
            (ResizeEdge.Bottom, new(r.X + CornerGrip, r.Bottom - EdgeGrip, Math.Max(0, r.Width - 2 * CornerGrip), EdgeGrip), Cursors.SizeNS),
            (ResizeEdge.Left | ResizeEdge.Top, new(r.X, r.Y, CornerGrip, CornerGrip), Cursors.SizeNWSE),
            (ResizeEdge.Right | ResizeEdge.Bottom, new(r.Right - CornerGrip, r.Bottom - CornerGrip, CornerGrip, CornerGrip), Cursors.SizeNWSE),
            (ResizeEdge.Right | ResizeEdge.Top, new(r.Right - CornerGrip, r.Y, CornerGrip, CornerGrip), Cursors.SizeNESW),
            (ResizeEdge.Left | ResizeEdge.Bottom, new(r.X, r.Bottom - CornerGrip, CornerGrip, CornerGrip), Cursors.SizeNESW),
        ];
        foreach (var (edge, zone, cursor) in zones)
        {
            if ((edge & ~allowed) != 0) continue;   // separator readings: their two ends only
            var grip = new Rectangle
            {
                Width = zone.Width, Height = zone.Height, Fill = Brushes.Transparent, Cursor = cursor, Focusable = true,
                Tag = new ResizeGrip(card, edge, inner),
            };
            grip.MouseLeftButtonDown += OnGripDown;
            grip.MouseMove += OnGripMove;
            grip.MouseLeftButtonUp += OnGripUp;
            grip.LostMouseCapture += (_, _) => EndResize();
            grip.KeyDown += (_, e) => { if (e.Key == Key.Escape) { EndResize(); e.Handled = true; } };
            Place(grip, zone);
        }
    }

    CardView? _resized;
    int _innerItem = -1;
    ResizeEdge _edge;
    GridCard? _candidate;

    void OnGripDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;   // neither the card nor the window moves
        if (sender is not Rectangle { Tag: ResizeGrip g } grip) return;
        BeginResize(g.Card, g.Edge, g.Inner);
        grip.Focus();
        grip.CaptureMouse();
    }

    void OnGripMove(object sender, MouseEventArgs e)
    {
        if (_resized is null || e.LeftButton != MouseButtonState.Pressed) return;
        ResizeTo(e.GetPosition(CardsHost));
    }

    void OnGripUp(object sender, MouseButtonEventArgs e)
    {
        if (_resized is null) return;
        e.Handled = true;
        DropResize();
    }

    /// <summary>Starts resizing a card (or reading <paramref name="inner"/> placed in it) from <paramref name="edge"/>, as a press on that grip would.</summary>
    internal void BeginResize(CardView card, ResizeEdge edge, int inner = -1)
    {
        _resized = card;
        _innerItem = inner;
        _edge = edge;
        _candidate = null;
    }

    /// <summary>Moves the dragged edge to a panel point: the outline snaps to the cell lines, accent if it fits, red if not.</summary>
    internal void ResizeTo(Point p)
    {
        if (_resized is null) return;
        bool innerItem = _innerItem >= 0 && _resized.Card.Inner is { } list && _innerItem < list.Count;
        var g = innerItem ? InnerGeometry(_resized) : Geometry.Grid;
        var min = !innerItem ? Grid.MinSizeOf(_resized.Card)
            : _resized.Card.IsSeparator
                ? (_resized.Card.IsHorizontal ? (Separators.MinLength(true, Grid.CellSize), _resized.Card.H) : (_resized.Card.W, Separators.MinLength(false, Grid.CellSize)))
                : g.MinCard;
        var c = g.Resize(innerItem ? _resized.Card.Inner![_innerItem] : _resized.Card, _edge, p, min);
        _candidate = c;
        bool fits = innerItem ? _resized.Card.InnerFits(c, _innerItem) : Grid.Fits(c, _resized.Index);
        var r = g.Rect(c);
        Canvas.SetLeft(_preview, r.X);
        Canvas.SetTop(_preview, r.Y);
        _preview.Width = r.Width;
        _preview.Height = r.Height;
        _preview.Stroke = new SolidColorBrush(fits ? _resized.Content.Accent : Palette.Hot);
        _preview.Visibility = Visibility.Visible;
    }

    /// <summary>Ends a resize: applies the outlined rectangle if it fits and changed, otherwise leaves the card as it was.</summary>
    internal void DropResize()
    {
        var card = _resized;
        var c = _candidate;
        int item = _innerItem;
        EndResize();
        if (card is null || c is null) return;
        if (item >= 0)
        {
            if (card.Card.Inner is { } list && item < list.Count && c != list[item] && card.Card.InnerFits(c, item))
                _onInnerResize?.Invoke(card.Index, item, c);
            return;
        }
        if (c == card.Card) return;
        if (Grid.Fits(c, card.Index)) _onResize?.Invoke(card.Index, c);
    }

    void EndResize()
    {
        _resized = null;
        _innerItem = -1;
        _candidate = null;
        _preview.Visibility = Visibility.Collapsed;
        if (Mouse.Captured is Rectangle { Tag: ResizeGrip } grip) grip.ReleaseMouseCapture();
    }

    void Place(FrameworkElement e, Rect r)
    {
        Canvas.SetLeft(e, r.X);
        Canvas.SetTop(e, r.Y);
        CardsHost.Children.Add(e);
    }

    // --- dragging a card (unlocked) ---

    CardView? _dragged;
    Vector _grab;          // pointer offset from the card's top-left corner
    (int Col, int Row)? _target;
    void OnCardDown(object sender, MouseButtonEventArgs e)
    {
        // A press on a head stat or a free cell of a CPU / GPU card opens the window's menu instead of dragging the card.
        // (a press on a stat's number starts at a Run, which is not a Visual: its parent is a logical one)
        for (var d = e.OriginalSource as DependencyObject; d is not null && d != sender;
             d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is FrameworkElement { Tag: CanvasTarget.HeadSlot or CanvasTarget.InnerCell })
                return;
        e.Handled = true;   // the window would otherwise move the whole panel
        if (e.ClickCount > 1 || sender is not CardView card) return;
        _dragged = card;
        _grab = e.GetPosition(card) - new Point(0, 0);
        _target = null;
        card.Focus();
        card.CaptureMouse();
    }

    void OnCardMove(object sender, MouseEventArgs e)
    {
        if (_dragged is null || !ReferenceEquals(sender, _dragged) || e.LeftButton != MouseButtonState.Pressed) return;
        var corner = e.GetPosition(CardsHost) - _grab;
        // the cell nearest the card's top-left corner
        var g = Geometry.Grid;
        var cell = g.CellAt(corner + new Vector(g.CellW / 2, g.CellH / 2));
        PreviewAt(cell.Col, cell.Row);
    }

    /// <summary>Shows where the dragged card would land: accent if it fits there, red if not.</summary>
    internal void PreviewAt(int col, int row)
    {
        if (_dragged is null) return;
        var c = _dragged.Card;
        _target = (col, row);
        bool fits = Grid.Fits(c with { Col = col, Row = row }, _dragged.Index);
        var r = Geometry.Grid.Rect(col, row, c.W, c.H);
        Canvas.SetLeft(_preview, r.X);
        Canvas.SetTop(_preview, r.Y);
        _preview.Width = r.Width;
        _preview.Height = r.Height;
        _preview.Stroke = new SolidColorBrush(fits ? _dragged.Content.Accent : Palette.Hot);
        _preview.Visibility = Visibility.Visible;
    }

    void OnCardUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragged is null) return;
        e.Handled = true;
        DropCard();
    }

    /// <summary>Ends a drag at the previewed cell: moves the card if it fits there, otherwise leaves it where it was.</summary>
    internal void DropCard()
    {
        var card = _dragged;
        var target = _target;
        EndDrag();
        if (card is null || target is not { } t || (t.Col == card.Card.Col && t.Row == card.Card.Row)) return;
        if (Grid.Fits(card.Card with { Col = t.Col, Row = t.Row }, card.Index)) _onMove?.Invoke(card.Index, t.Col, t.Row);
    }

    /// <summary>Starts dragging a card as a press on it would (for tests and keyboard-free use).</summary>
    internal void BeginDrag(CardView card)
    {
        _dragged = card;
        _target = null;
    }

    void EndDrag()
    {
        var card = _dragged;
        _dragged = null;
        _preview.Visibility = Visibility.Collapsed;
        if (card is not null && card.IsMouseCaptured) card.ReleaseMouseCapture();
    }
}
