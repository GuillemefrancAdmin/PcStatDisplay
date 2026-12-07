using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;
using PcStatDisplay.Layout;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// One card on the grid: border, accent tint, and the content's richest variant for its size.
/// <list type="bullet">
/// <item>Single readings are laid out at the card's size divided by a scale ≥ 1 (the card over the variant's design
/// size), then scaled up uniformly: a bigger card shows bigger text, never smaller than the design size.</item>
/// <item>CPU / GPU overviews bigger than their head draw the head at its design size in the top-left cells (with a title
/// row from 4×3); the rest of the card is a small grid of the canvas's cells: readings placed there (each a small card of
/// at least the smallest card, resizable like canvas cards) and, while unlocked, a dashed "+" in every free cell.</item>
/// <item>Cell counts are converted from Medium cells for the grid's cell size (<see cref="CellScale"/>); design sizes stay
/// the Medium pixel sizes.</item>
/// <item>Groups (Fans, Storage, Network) show one tile per cell.</item>
/// </list>
/// DataContext: MainViewModel (inherited).
/// </summary>
public class CardView : Canvas
{
    public const double TitleHeight = 34, Inset = 8;

    public Layout.GridCard Card { get; }
    public int Index { get; }
    public CardContent Content { get; }
    public CardVariant Variant { get; }
    /// <summary>The scale applied to the variant (1 at its design size).</summary>
    public double Scale { get; }
    /// <summary>The free cells of an overview card's free area (relative to the card); empty for other contents.</summary>
    public IReadOnlyList<Rect> InnerCells { get; } = [];
    /// <summary>The readings placed in an overview card, in <see cref="GridCard.Inner"/> order.</summary>
    public IReadOnlyList<CardView> InnerViews { get; } = [];
    /// <summary>A separator's readings (relative to it), in <see cref="GridCard.Inner"/> order; empty for other contents.</summary>
    public IReadOnlyList<Rect> ReadingRects { get; } = [];
    /// <summary>A zone card's cards, each drawn as a card at its cells (relative to the zone), in <see cref="GridCard.Inner"/>
    /// order; empty for other contents. They take no mouse input: a click anywhere in the zone is on the zone card.</summary>
    public IReadOnlyList<CardView> ZoneViews { get; } = [];
    /// <summary>The grid the card is laid out on.</summary>
    public GridGeometry Geometry { get; }

    public bool IsOverview => Content.Kind is CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2;
    public bool IsZone => Content.Kind == CardKind.Zone;

    public CardView(Layout.GridCard card, int index, GridGeometry geometry, bool locked = true)
    {
        card = card with { CellSize = geometry.Size };   // head size and variant on this grid's cells
        using var renamed = CardLabels.Use(card.Labels);   // the card's renamed labels, for everything drawn in it
        using var gauges = GaugeStyles.Use(card.Gauge);    // and its gauge shape
        using var totals = MemoryTotals.Use(card.ShowTotal);   // and whether memory shows its total
        using var maxes = ReadingMaxes.Use(card);               // and whether readings show their maximum
        Card = card;
        Index = index;
        Content = CardCatalog.Find(card.Content) ?? throw new ArgumentException($"Unknown card {card.Content}");
        Variant = Content.VariantFor(card.W, card.H, geometry.Size);
        var minCells = CardContent.MinCells(Variant, geometry.Size);
        Geometry = geometry;
        Tag = new CanvasTarget.Card(index);   // the Canvas menu shows this card's actions
        var rect = geometry.Rect(card);
        Width = rect.Width;
        Height = rect.Height;
        if (Content.Kind == CardKind.Separator)
        {
            Scale = 1;
            (InnerCells, ReadingRects) = BuildSeparator(card, geometry);
            return;
        }
        bool small = card.W == 1 && card.H == 1;
        var accent = Content.Kind is CardKind.Reading or CardKind.Group or CardKind.DriveOverview or CardKind.Zone ? Content.Accent : CardVisuals.Accent(Content.Kind);

        // A plain card keeps its outline box (transparent: it still takes clicks and drags) but draws no background,
        // border or tint.
        Children.Add(new Border
        {
            Width = rect.Width, Height = rect.Height, CornerRadius = new CornerRadius(small ? 10 : 14), BorderThickness = new Thickness(1),
            Background = card.Plain ? Brushes.Transparent : new SolidColorBrush(Palette.Card),
            BorderBrush = card.Plain ? Brushes.Transparent : new SolidColorBrush(Palette.CardEdge),
        });
        if (!card.Plain)
            Children.Add(new Rectangle
            {
                Width = rect.Width, Height = Math.Min(rect.Height * 0.6, 140), RadiusX = 14, RadiusY = 14,
                Opacity = small ? 0.16 : 0.13, IsHitTestVisible = false, Fill = new LinearGradientBrush(accent, Palette.Card, 90),
            });

        if (IsZone)
        {
            Scale = 1;
            if (!string.IsNullOrEmpty(card.Name)) ToolTip = card.Name;
            ZoneViews = AddZone(card, geometry);
            return;
        }

        // An overview bigger than its head keeps the head at design size in its own cells, the rest is its free area;
        // every other card uses its whole rectangle and scales its variant.
        bool slotted = IsOverview && card.HasInnerArea;
        var headCells = card.HeadSize ?? minCells;   // a gauge-only head (its stats all emptied) is narrower than the variant
        var area = slotted ? new Rect(0, 0, geometry.SpanW(headCells.W), geometry.SpanH(headCells.H)) : new Rect(0, 0, rect.Width, rect.Height);
        if (slotted)
        {
            var (cells, views) = AddInner(card, area, geometry, locked);
            InnerCells = cells;
            InnerViews = views;
        }

        bool titled = CardVisuals.HasTitle(Content, Variant);
        if (titled)
        {
            CardVisuals.Add(this, new Rectangle { Width = 5, Height = 21, RadiusX = 2.5, RadiusY = 2.5, Fill = new SolidColorBrush(accent) }, 14, 9);
            // The full name ("GPU 2 · Gigabyte RTX 5060 Ti") needs the head's width; narrower variants show the short label.
            bool full = Variant.Name == "head" && !card.GaugeOnly;
            // a GPU's full name comes from the card model; it can be renamed under its short label ("GPU 1")
            bool live = full && Content.Kind != CardKind.Cpu;
            string key = live || !full ? Content.Label : CardVisuals.Title(Content.Kind), shown = CardLabels.L(key);
            var title = CardVisuals.Text("Val2", live && shown == key ? "" : shown);
            title.SetResourceReference(FrameworkElement.StyleProperty, "Title");
            title.Foreground = new SolidColorBrush(accent);
            if (live && shown == key)
                title.SetBinding(TextBlock.TextProperty, new Binding((Content.Kind == CardKind.Gpu1 ? "Gpu1Card" : "Gpu2Card") + ".Title"));
            CardVisuals.Add(this, title, 27, 3);
        }

        var body = titled ? new Rect(Inset, TitleHeight, area.Width - 2 * Inset, area.Height - TitleHeight) : area;
        if (Content.Kind is CardKind.Group or CardKind.DriveOverview)
        {
            Scale = 1;
            CardVisuals.Add(this, CardVisuals.Build(Content, Variant, body.Width, body.Height, card, geometry, index, locked), body.X, body.Y);
            return;
        }
        // Design size: the variant's minimum cells on the Medium header-bar grid, whatever the cell size, so every
        // variant keeps the one pixel layout it was designed (and tested) at and is only ever scaled up.
        // (a variant with its own pixel size, a temperature's strip and mini, is drawn at that size)
        double designW = Variant.Design.W - (titled ? 2 * Inset : 0);
        double designH = Variant.Design.H - (titled ? TitleHeight : 0);
        // a gauge-only head is scaled by its height (the gauge is drawn as wide as it is tall)
        Scale = card.GaugeOnly && slotted ? Math.Max(1, body.Height / designH) : Math.Max(1, Math.Min(body.Width / designW, body.Height / designH));
        var content = CardVisuals.Build(Content, Variant, body.Width / Scale, body.Height / Scale, card, geometry, index, locked);
        if (Scale > 1.001) content.LayoutTransform = new ScaleTransform(Scale, Scale);
        CardVisuals.Add(this, content, body.X, body.Y);

    }

    /// <summary>
    /// The free area of an overview card: each placed reading as a small card at its cells, and while unlocked a dashed
    /// "+" in every free cell (the same cells as the canvas). Returns the free cells and the placed readings' views.
    /// </summary>
    (List<Rect> Cells, List<CardView> Views) AddInner(Layout.GridCard card, Rect head, GridGeometry geometry, bool locked)
    {
        var edge = new SolidColorBrush(Palette.CardEdge);
        // thin lines between the head and the free area
        if (head.Right < Width - 1)
            CardVisuals.Add(this, new Rectangle { Width = 1, Height = head.Height - 20, Fill = edge }, head.Right + GridGeometry.Gap / 2, 10);
        if (head.Bottom < Height - 1)
            CardVisuals.Add(this, new Rectangle { Width = Width - 28, Height = 1, Fill = edge }, 14, head.Bottom + GridGeometry.Gap / 2);

        var views = new List<CardView>();
        var inner = card.Inner ?? [];
        for (int k = 0; k < inner.Count; k++)
        {
            if (CardCatalog.Find(inner[k].Content) is null) continue;
            var view = new CardView(inner[k] with { Col = 0, Row = 0 }, Index, geometry, locked) { Tag = new CanvasTarget.InnerCard(Index, k) };
            var at = geometry.CellInCard(inner[k].Col, inner[k].Row);
            CardVisuals.Add(this, view, at.X, at.Y);
            views.Add(view);
        }
        var cells = new List<Rect>();
        for (int j = 0; j < card.H; j++)
            for (int i = 0; i < card.W; i++)
            {
                if (!card.InnerFree(i, j)) continue;
                var cell = geometry.CellInCard(i, j);
                cells.Add(cell);
                if (locked) continue;
                CardVisuals.Add(this, new FreeCell { Width = cell.Width, Height = cell.Height, Tag = new CanvasTarget.InnerCell(Index, i, j) }, cell.X, cell.Y);
            }
        return (cells, views);
    }

    /// <summary>
    /// A zone card's cards: each one a locked card (no free-cell placeholders) at its cells in the zone. They don't take
    /// the mouse, so a right-click or a drag anywhere in the zone hits the zone card itself (its <see cref="CanvasTarget.Card"/>).
    /// </summary>
    List<CardView> AddZone(Layout.GridCard card, GridGeometry geometry)
    {
        var views = new List<CardView>();
        foreach (var c in card.Inner ?? [])
        {
            if (c.IsZone || CardCatalog.Find(c.Content) is null) continue;
            var view = new CardView(c with { Col = 0, Row = 0 }, Index, geometry, locked: true)
            {
                Tag = new CanvasTarget.Card(Index), IsHitTestVisible = false,
            };
            var at = geometry.CellInCard(c.Col, c.Row);
            CardVisuals.Add(this, view, at.X, at.Y);
            views.Add(view);
        }
        return views;
    }

    /// <summary>
    /// A legacy separator with readings: no card background, a thin colour rule in the gap on its long side facing the
    /// panel's centre, and each reading over its cells. Empty separator cards are converted to movable gap lines.
    /// </summary>
    (List<Rect> Cells, List<Rect> Readings) BuildSeparator(Layout.GridCard card, GridGeometry g)
    {
        Background = Brushes.Transparent;
        bool h = card.IsHorizontal;
        var at = g.Rect(card);
        var stops = new GradientStopCollection
        {
            new(Colors.Transparent, 0), new(Palette.Cpu, 0.17), new(Palette.Gpu1, 0.5), new(Palette.Gpu2, 0.83), new(Colors.Transparent, 1),
        };
        var rule = new Rectangle
        {
            Width = h ? Width : 3, Height = h ? 3 : Height, Opacity = 0.9, IsHitTestVisible = false,
            Fill = new LinearGradientBrush(stops, new Point(0, 0), h ? new Point(1, 0) : new Point(0, 1)),
        };
        double centreX = at.X + at.Width / 2, centreY = at.Y + at.Height / 2;
        if (!card.Plain) CardVisuals.Add(this, rule,
            h ? 0 : centreX < CanvasGeometry.SurfaceW / 2 ? Width + 1.5 : -4.5,
            !h ? 0 : centreY < CanvasGeometry.SurfaceH / 2 ? Height + 1.5 : -4.5);

        var readings = new List<Rect>();
        var inner = card.Inner ?? [];
        for (int k = 0; k < inner.Count; k++)
        {
            var r = new Rect(inner[k].Col * (g.CellW + GridGeometry.Gap), inner[k].Row * (g.CellH + GridGeometry.Gap), g.SpanW(inner[k].W), g.SpanH(inner[k].H));
            readings.Add(r);
            if (SensorCatalog.Find(inner[k].Content) is not { } def) continue;
            FrameworkElement view;
            if (h)
            {
                var item = new BarItem { Def = CardLabels.Def(def), Width = r.Width, Height = r.Height };
                item.SetBinding(BarItem.SnapshotProperty, new Binding("Snapshot"));
                if (def.TextPath is { } path) item.SetBinding(BarItem.TextValueProperty, new Binding(path));
                view = item;
            }
            else
            {
                var tile = CardVisuals.NewTile(def, r.Width);
                tile.Background = Brushes.Transparent;
                var holder = new Canvas { Width = r.Width, Height = r.Height, Background = Brushes.Transparent };
                CardVisuals.Add(holder, tile, 0, (r.Height - StatTile.TileHeight) / 2);
                view = holder;
            }
            view.Tag = new CanvasTarget.InnerCard(Index, k);
            CardVisuals.Add(this, view, r.X, r.Y);
        }
        return ([], readings);
    }
}
