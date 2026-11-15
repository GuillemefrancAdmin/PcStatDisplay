using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>Applies a reading's value function to the snapshot (for bindings that need a number, e.g. gauges).</summary>
sealed class ReadingConverter(Func<PanelSnapshot, double?> value) : IValueConverter
{
    public object? Convert(object? v, Type t, object? p, CultureInfo c) => value(v as PanelSnapshot ?? PanelSnapshot.Empty);
    public object ConvertBack(object? v, Type t, object? p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>
/// Draws a content's variant for a given body size (in the variant's own, unscaled coordinates: at least its design
/// size). <see cref="CardView"/> scales the result to the card. All text keeps the readability sizes: labels 24 px,
/// stats 44 px, values ≥ 40 px.
/// </summary>
static class CardVisuals
{
    static readonly FormatConverter Fmt = new();

    /// <summary>Overview variants with a title row in the card (the others carry their own names).</summary>
    public static bool HasTitle(CardContent c, CardVariant v) => c.Kind is CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 && v.Name is "gauge" or "head";

    public static string Title(CardKind kind) => kind == CardKind.Cpu ? "CPU · Ryzen 9 9950X3D" : "";

    /// <param name="index">The card's index on the grid, for the head stat placeholders' <see cref="CanvasTarget.HeadSlot"/>.</param>
    /// <param name="locked">While unlocked, the head stats are outlined as placeholders.</param>
    public static FrameworkElement Build(CardContent c, CardVariant v, double w, double h, Layout.GridCard card, GridGeometry g,
        int index = -1, bool locked = true) => (c.Kind, v.Name) switch
    {
        (CardKind.Group, _) => Group(c, card, g),
        (CardKind.DriveOverview, _) => DriveOverview(card, w, h, index, locked),
        (CardKind.Reading, "gauge") => ReadingGauge(c.Reading!, w, h),
        (CardKind.Reading, "line") => LineItem(c.Reading!, w, h),
        (CardKind.Reading, _) => Tile(c.Reading!, w, h),
        (_, "line") => LineItem(SensorCatalog.Find(Ids(c.Kind).Load)!, w, h),
        (_, "load") => Tile(SensorCatalog.Find(Ids(c.Kind).Load)!, w, h),
        (_, "load+temp") => Pair(SensorCatalog.Find(Ids(c.Kind).Load)!, SensorCatalog.Find(Ids(c.Kind).Temp)!, w, h),
        (_, "gauge") => OverviewGauge(c.Kind, w, h, card, index, locked),
        _ => OverviewHead(c.Kind, w, h, card, index, locked),
    };

    static Canvas DriveOverview(GridCard card, double w, double h, int index, bool locked)
    {
        var canvas = new Canvas { Width = w, Height = h };
        double width = (w - 2 * GridGeometry.Gap) / 3, height = (h - 6 * GridGeometry.Gap) / 7;
        for (int row = 0; row < 7; row++)
            for (int col = 0; col < 3; col++)
            {
                int slot = row * 3 + col;
                var zone = new Rect(col * (width + GridGeometry.Gap), row * (height + GridGeometry.Gap), width, height);
                var id = card.HeadAt(slot);
                var def = SensorCatalog.Find(id);
                if (def is not null)
                {
                    var item = NewLine(def, Math.Max(100, zone.Width));
                    item.Height = Math.Max(44, zone.Height);
                    Add(canvas, new Viewbox { Width = zone.Width, Height = zone.Height, Stretch = Stretch.Uniform, Child = item }, zone.X, zone.Y);
                }
                else if (!locked)
                    Add(canvas, new FreeCell { Width = zone.Width, Height = zone.Height, IsHitTestVisible = false }, zone.X, zone.Y);
                Add(canvas, new Rectangle
                {
                    Width = zone.Width, Height = zone.Height, Fill = Brushes.Transparent,
                    Tag = new CanvasTarget.HeadSlot(index, slot), ToolTip = def?.Label,
                }, zone.X, zone.Y);
            }
        return canvas;
    }

    static (string Load, string Temp, string Prefix) Ids(CardKind k) => k switch
    {
        CardKind.Gpu1 => ("gpu1.load", "gpu1.temp", "Snapshot.Gpu1"),
        CardKind.Gpu2 => ("gpu2.load", "gpu2.temp", "Snapshot.Gpu2"),
        _ => ("cpu.load", "temp.cpu", "Snapshot"),
    };

    // --- single readings ---

    public static StatTile NewTile(SensorDef def, double width)
    {
        var tile = new StatTile { Def = def, Inset = 6, Width = width };
        tile.SetBinding(StatTile.SnapshotProperty, new Binding("Snapshot"));
        if (def.TextPath is { } path) tile.SetBinding(StatTile.TextValueProperty, new Binding(path));
        return tile;
    }

    static Canvas Tile(SensorDef def, double w, double h)
    {
        var canvas = new Canvas { Width = w, Height = h };
        Add(canvas, NewTile(def, w), 0, (h - StatTile.TileHeight) / 2);
        return canvas;
    }

    /// <summary>A reading on one line (as in the header bar), vertically centred.</summary>
    public static BarItem NewLine(SensorDef def, double width)
    {
        var item = new BarItem { Def = def, Width = width, Height = CanvasGeometry.StripH };
        item.SetBinding(BarItem.SnapshotProperty, new Binding("Snapshot"));
        if (def.TextPath is { } path) item.SetBinding(BarItem.TextValueProperty, new Binding(path));
        return item;
    }

    /// <summary>A compact tile (name over a 32 px value), for 2×1 cards and blocks.</summary>
    public static StatTile NewCompact(SensorDef def, double width)
    {
        var tile = NewTile(def, width);
        tile.Compact = true;
        return tile;
    }

    static Canvas LineItem(SensorDef def, double w, double h)
    {
        var canvas = new Canvas { Width = w, Height = h };
        Add(canvas, NewCompact(def, w), 0, (h - StatTile.CompactHeight) / 2);
        return canvas;
    }

    /// <summary>A reading in a block of cells: a tile in a 2-row block, a compact tile in a 1-row block.</summary>
    public static StatTile NewBlockItem(SensorDef def, Rect block, Canvas parent)
    {
        var tile = block.Height >= StatTile.TileHeight ? NewTile(def, block.Width) : NewCompact(def, block.Width);
        tile.Background = Brushes.Transparent;   // the whole tile takes the right-click
        Add(parent, tile, block.X, block.Y + (block.Height - tile.Height) / 2);
        return tile;
    }

    /// <summary>
    /// Splits the cells [<paramref name="col0"/>, <paramref name="col1"/>) × [<paramref name="row0"/>,
    /// <paramref name="row1"/>) of a card into blocks: tile blocks (2×2 on Medium cells) while their rows fit, then line
    /// blocks (2×1 on Medium) in the rows left; leftover columns and rows stay empty. Block sizes are converted for the
    /// grid's cell size. Rectangles are relative to the card, in reading order.
    /// </summary>
    public static List<Rect> Blocks(GridGeometry g, int col0, int col1, int row0, int row1)
    {
        var tile = CellScale.Cells(g.Size, 2, 2);
        var line = CellScale.Cells(g.Size, 2, 1);
        var blocks = new List<Rect>();
        for (int j = row0; j < row1;)
        {
            var (w, h) = j + tile.H <= row1 ? tile : j + line.H <= row1 ? line : (0, 0);
            if (h == 0) break;
            for (int i = col0; i + w <= col1; i += w)
            {
                var first = g.CellInCard(i, j);
                blocks.Add(new Rect(first.X, first.Y, g.SpanW(w), g.SpanH(h)));
            }
            j += h;
        }
        return blocks;
    }

    static Canvas Pair(SensorDef a, SensorDef b, double w, double h)
    {
        var canvas = new Canvas { Width = w, Height = h };
        Add(canvas, NewTile(a, w / 2), 0, (h - StatTile.TileHeight) / 2);
        Add(canvas, NewTile(b, w / 2), w / 2, (h - StatTile.TileHeight) / 2);
        Add(canvas, Line(1, StatTile.TileHeight - 14), w / 2, (h - StatTile.TileHeight) / 2 + 6);
        return canvas;
    }

    static Canvas ReadingGauge(SensorDef def, double w, double h)
    {
        var canvas = new Canvas { Width = w, Height = h };
        var name = Text("Title", def.Name);
        name.Foreground = new SolidColorBrush(def.Accent);
        Add(canvas, name, 12, 4);
        double g = Math.Min(w - 20, h - 40);
        var gauge = new RingGauge
        {
            Width = g, Height = g, Accent = def.Accent, UnitLabel = "%", UnitPt = 21,
            ValueFontSize = Math.Clamp(g * 0.32, 40, 72),
        };
        gauge.SetBinding(RingGauge.ValueProperty, new Binding("Snapshot") { Converter = new ReadingConverter(def.Value!) });
        Add(canvas, gauge, (w - g) / 2, 36);
        return canvas;
    }

    // --- overviews ---

    static RingGauge Gauge(CardKind kind, double g, double unitPt)
    {
        var gauge = new RingGauge
        {
            Width = g, Height = g, Accent = Accent(kind), UnitLabel = "LOAD", UnitPt = unitPt,
            ValueFontSize = Math.Clamp(Math.Round(g * 0.32), 40, 72),
        };
        string prefix = Ids(kind).Prefix;
        gauge.SetBinding(RingGauge.ValueProperty, new Binding(kind == CardKind.Cpu ? "Snapshot.CpuLoad" : prefix + ".Load"));
        if (Display.ShowPeaks) gauge.SetBinding(RingGauge.PeakProperty, new Binding(kind switch
        {
            CardKind.Gpu1 => "Peaks.Gpu1Load", CardKind.Gpu2 => "Peaks.Gpu2Load", _ => "Peaks.CpuLoad",
        }));
        return gauge;
    }

    public static Color Accent(CardKind k) => k switch { CardKind.Gpu1 => Palette.Gpu1, CardKind.Gpu2 => Palette.Gpu2, _ => Palette.Cpu };

    /// <summary>Label (24 px) with its value (44 px, unit 24 px) under it; the value's glyphs start just below the label's.</summary>
    static void Stat(Canvas canvas, string label, string path, string unit, double x, double y)
    {
        Add(canvas, Text("Lbl", label), x, y);
        var value = Text("Val", null);
        value.FontSize = 44;
        var number = new Run();
        bool temp = Units.IsTemperature(unit);
        number.SetBinding(Run.TextProperty, new Binding(path) { Converter = Fmt, ConverterParameter = temp ? "tempnum" : null, Mode = BindingMode.OneWay });
        var u = new Run(temp ? Units.TemperatureUnit : unit);
        u.SetResourceReference(FrameworkContentElement.StyleProperty, "UnitRun");
        value.Inlines.Add(number);
        value.Inlines.Add(u);
        Add(canvas, value, x, y + 18);
    }

    /// <summary>RAM / VRAM row: label with the unit and a bar under it, the number right-aligned at 40 px.</summary>
    static void UsedRow(Canvas canvas, CardKind kind, double x, double y, double width)
    {
        bool cpu = kind == CardKind.Cpu;
        Add(canvas, Text("Lbl", cpu ? "RAM MB" : "VRAM MB"), x, y);
        var bar = new MeterBar
        {
            Width = 80, Height = 10, Accent = cpu ? Palette.Mem : Accent(kind),
            Maximum = cpu ? PanelSnapshot.MemoryTotalMb : GpuReading.VramTotalMb,
            Limit1 = cpu ? 52429 : 13107, Limit2 = cpu ? 58982 : 14746, Limit3 = cpu ? 62259 : 15565,
        };
        bar.SetBinding(MeterBar.ValueProperty, new Binding(cpu ? "Snapshot.MemoryUsedMb" : Ids(kind).Prefix + ".VramUsedMb"));
        if (Display.ShowPeaks) bar.SetBinding(MeterBar.PeakProperty, new Binding(cpu ? "MemoryPeakMb" : (kind == CardKind.Gpu1 ? "Gpu1Card" : "Gpu2Card") + ".VramPeakMb"));
        Add(canvas, bar, x, y + 32);
        var value = Text("Val", null);
        value.TextAlignment = TextAlignment.Right;
        value.Width = Math.Max(0, width - 92);
        value.SetBinding(TextBlock.TextProperty, new Binding(cpu ? "Snapshot.MemoryUsedMb" : Ids(kind).Prefix + ".VramUsedMb") { Converter = Fmt });
        Add(canvas, value, x + 92, y - 4);
    }

    /// <summary>The gauge variant: gauge, then head stats 0 and 1 (CPU: temperature, power) or 0 and 2 (GPU).</summary>
    static Canvas OverviewGauge(CardKind kind, double w, double h, Layout.GridCard card, int index, bool locked)
    {
        var canvas = new Canvas { Width = w, Height = h };
        double g = Math.Min(h - 2, w - 122);
        Add(canvas, Gauge(kind, g, 18), 0, (h - g) / 2);
        double x = g + 10, top = (h - 144) / 2, zw = w - x + 4;
        string p = Ids(kind).Prefix;
        bool cpu = kind == CardKind.Cpu;
        HeadStat(canvas, card, 0, new Rect(x - 4, top - 2, zw, 72), index, locked,
            () => Stat(canvas, cpu ? "CPU TEMP" : "GPU TEMP", cpu ? "Snapshot.CpuTemp" : p + ".Temp", "°C", x, top));
        HeadStat(canvas, card, cpu ? 1 : 2, new Rect(x - 4, top + 70, zw, 72), index, locked,
            () => Stat(canvas, "POWER", cpu ? "Snapshot.CpuPower" : p + ".Power", " W", x, top + 72));
        return canvas;
    }

    /// <summary>The full head: gauge, then the head stats (see <see cref="HeadStats"/>) with the RAM / VRAM row last.</summary>
    static Canvas OverviewHead(CardKind kind, double w, double h, Layout.GridCard card, int index, bool locked)
    {
        var canvas = new Canvas { Width = w, Height = h };
        double g = Math.Min(h - 2, w - 200);
        Add(canvas, Gauge(kind, g, 21), 0, (h - g) / 2);
        double x = g + 10, col = w - x, top = (h - 190) / 2, zx = x - 4, zw = col + 4;
        var used = new Rect(zx, top + 140, zw, Math.Max(StatTile.CompactHeight, h - top - 140));
        string p = Ids(kind).Prefix;
        if (kind == CardKind.Cpu)
        {
            HeadStat(canvas, card, 0, new Rect(zx, top - 2, zw, 72), index, locked, () => Stat(canvas, "CPU TEMP", "Snapshot.CpuTemp", "°C", x, top));
            HeadStat(canvas, card, 1, new Rect(zx, top + 70, zw, 70), index, locked, () => Stat(canvas, "POWER", "Snapshot.CpuPower", " W", x, top + 72));
            HeadStat(canvas, card, 2, used, index, locked, () => UsedRow(canvas, kind, x, top + 144, col));
        }
        else
        {
            double half = col / 2;
            HeadStat(canvas, card, 0, new Rect(zx, top - 2, half, 72), index, locked, () => Stat(canvas, "GPU", p + ".Temp", "°C", x, top));
            HeadStat(canvas, card, 1, new Rect(zx + half, top - 2, half + 4, 72), index, locked, () => Stat(canvas, "MEM", p + ".MemoryTemp", "°C", x + half, top));
            HeadStat(canvas, card, 2, new Rect(zx, top + 70, half, 70), index, locked, () => Stat(canvas, "POWER", p + ".Power", " W", x, top + 72));
            HeadStat(canvas, card, 3, new Rect(zx + half, top + 70, half + 4, 70), index, locked, () => Stat(canvas, "LIMIT", p + ".PowerLimit", "%", x + half, top + 72));
            HeadStat(canvas, card, 4, used, index, locked, () => UsedRow(canvas, kind, x, top + 144, col));
        }
        return canvas;
    }

    /// <summary>
    /// One head stat placeholder in <paramref name="zone"/>: the default look (<paramref name="drawDefault"/>) for its
    /// default reading, nothing (a dashed "+" while unlocked) when emptied, otherwise the chosen reading as a compact tile. A transparent zone on top carries its
    /// <see cref="CanvasTarget.HeadSlot"/> (right-click / click to choose); while unlocked it is outlined with dashes.
    /// </summary>
    static void HeadStat(Canvas canvas, Layout.GridCard card, int stat, Rect zone, int index, bool locked, Action drawDefault)
    {
        string? id = card.HeadAt(stat);
        bool cleared = id == HeadStats.Cleared;
        if (cleared)
        {
            // an emptied stat: blank while locked, a dashed "+" placeholder while unlocked
            if (!locked) Add(canvas, new FreeCell { Width = zone.Width, Height = zone.Height, IsHitTestVisible = false }, zone.X, zone.Y);
        }
        else if (id == HeadStats.Default(card.Content, stat)) drawDefault();
        else if (SensorCatalog.Find(id) is { } def)
        {
            var tile = NewCompact(def, zone.Width - 2);
            tile.Inset = 3;   // narrow zones (GPU halves): every pixel for the number
            Add(canvas, tile, zone.X + 1, zone.Y + Math.Max(0, (zone.Height - StatTile.CompactHeight) / 2));
        }
        var hit = new Rectangle
        {
            Width = zone.Width, Height = zone.Height, RadiusX = 6, RadiusY = 6, Fill = Brushes.Transparent,
            Tag = new CanvasTarget.HeadSlot(index, stat),
        };
        if (!locked && !cleared)
        {
            hit.Stroke = new SolidColorBrush(Palette.Muted) { Opacity = 0.45 };
            hit.StrokeThickness = 1;
            hit.StrokeDashArray = [4, 3];
        }
        Add(canvas, hit, zone.X, zone.Y);
    }

    /// <summary>The head stat placeholders drawn under <paramref name="root"/>.</summary>
    public static IEnumerable<FrameworkElement> HeadSlots(DependencyObject root)
    {
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
        {
            if (child is FrameworkElement { Tag: CanvasTarget.HeadSlot } f) yield return f;
            foreach (var d in HeadSlots(child)) yield return d;
        }
    }

    // --- groups ---

    /// <summary>One item per 2×2 block (a tile) or 2×1 block (a line), in reading order; when there are more readings than blocks, the last block shows "+N".</summary>
    static Canvas Group(CardContent c, Layout.GridCard card, GridGeometry g)
    {
        var rect = g.Rect(card);
        var canvas = new Canvas { Width = rect.Width, Height = rect.Height };
        var items = c.Items ?? [];
        var blocks = Blocks(g, 0, card.W, 0, card.H);
        int shown = items.Count <= blocks.Count ? items.Count : Math.Max(0, blocks.Count - 1);
        for (int i = 0; i < Math.Min(blocks.Count, items.Count); i++)
        {
            var block = blocks[i];
            if (i > 0 && Math.Abs(blocks[i - 1].Y - block.Y) < 0.5)   // a thin line between neighbours in a row
                Add(canvas, Line(1, Math.Min(block.Height, StatTile.TileHeight) - 14), block.X - GridGeometry.Gap / 2, block.Y + 7);
            if (i < shown) NewBlockItem(SensorCatalog.Find(items[i])!, block, canvas);
            else
            {
                var more = Text("Val2", $"+{items.Count - shown}");
                more.Foreground = new SolidColorBrush(Palette.Muted);
                more.Width = block.Width;
                more.TextAlignment = TextAlignment.Center;
                Add(canvas, more, block.X, block.Y + (block.Height - 34) / 2);
            }
        }
        return canvas;
    }

    // --- helpers ---

    public static TextBlock Text(string style, string? text)
    {
        var tb = new TextBlock();
        tb.SetResourceReference(FrameworkElement.StyleProperty, style);
        if (text is not null) tb.Text = text;
        return tb;
    }

    static Rectangle Line(double w, double h) => new() { Width = w, Height = h, Fill = new SolidColorBrush(Palette.CardEdge) };

    public static void Add(Canvas canvas, UIElement e, double x, double y)
    {
        Canvas.SetLeft(e, x);
        Canvas.SetTop(e, y);
        canvas.Children.Add(e);
    }
}
