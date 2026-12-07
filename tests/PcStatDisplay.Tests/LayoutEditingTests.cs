using System.IO;
using System.Text.Json;
using System.Windows.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Threading;
using PcStatDisplay.Controls;
using PcStatDisplay.Hosting;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Tests;

/// <summary>
/// Drives a real (unshown) MainWindow through its own menus with a temporary settings file: adding, showing, resizing,
/// removing and dragging cards on the grid, edit mode, and saving the grid only when the panel is locked.
/// </summary>
public sealed class LayoutEditingTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "panel-settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    MainWindow Open()
    {
        var w = new MainWindow(settingsPath: FilePath);
        w.Panel.DataContext = new MainViewModel();
        Refresh(w);
        return w;
    }

    static void Refresh(MainWindow w)
    {
        w.Panel.Measure(new Size(1280, 400));
        w.Panel.Arrange(new Rect(0, 0, 1280, 400));
        w.Panel.UpdateLayout();
    }

    /// <summary>The item <paramref name="header"/> of <paramref name="menu"/>, else of its submenus (the panel menu groups its items).</summary>
    static MenuItem Item(ItemsControl menu, string header) =>
        menu.Items.OfType<MenuItem>().SingleOrDefault(i => (string)i.Header == header) ?? MainWindow.FindItem(menu, header)
        ?? throw new Xunit.Sdk.XunitException($"no menu item {header}");

    static void Click(MenuItem item) => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

    static void Open(ContextMenu menu) => menu.RaiseEvent(new RoutedEventArgs(ContextMenu.OpenedEvent, menu));

    /// <summary>The Canvas menu as a right-click on <paramref name="on"/> opens it (null: the background).</summary>
    static ItemsControl CanvasMenu(MainWindow w, DependencyObject? on = null) => w.CanvasMenuFor(on);

    static MenuItem LockItem(MainWindow w) => w.MenuItemNamed("Lock panel");

    static string[] Headers(ItemsControl menu) => menu.Items.OfType<MenuItem>().Select(i => (string)i.Header).ToArray();

    static CardView CardOf(MainWindow w, string content) => w.Panel.Cards.Single(c => c.Card.Content == content);

    /// <summary>The cards on the canvas, separators left out.</summary>
    static int CardCount(MainWindow w) => w.Panel.Cards.Count(c => !c.Card.IsSeparator);

    static FreeCell CellAt(MainWindow w, int col, int row)
    {
        var r = w.Panel.Geometry.Grid.Rect(col, row, 1, 1);
        return w.Panel.FreeCells.Single(f => Math.Abs(Canvas.GetLeft(f) - r.X) < 0.5 && Math.Abs(Canvas.GetTop(f) - r.Y) < 0.5);
    }

    [Fact]
    public void Edit_cards_through_their_menus() => TestUi.Run(() =>
    {
        // First start: the blank canvas, unlocked, every cell a placeholder; then Layout ▸ Default layout.
        var w = Open();
        Assert.False(w.Panel.Locked);
        Assert.Empty(w.Panel.Cards);
        Assert.Empty(w.Panel.SeparatorViews);
        Assert.Equal(90, w.Panel.FreeCells.Count());   // 18 × 5 small squares
        Assert.All(w.Panel.FreeCells, f => Assert.InRange(f.Width, 62, 66));
        Click(Item(CanvasMenu(w), "Default layout"));
        Assert.Equal(3, CardCount(w));   // the three overviews fill the 4 rows under the header separator
        Assert.Single(w.Panel.SeparatorViews);
        Assert.Empty(w.Panel.FreeCells);

        // Remove the CPU overview: its 6×4 cells become free squares.
        Click(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Remove"));
        Assert.Equal(24, w.Panel.FreeCells.Count());

        // Add Storage on (0,1), under the header separator: its default 8×4 doesn't fit (column 7 is GPU 1), so 6×4.
        Click(Item(Item(CanvasMenu(w, CellAt(w, 0, 1)), "Overviews"), "Storage"));
        var storage = CardOf(w, "overview.storage");
        Assert.Equal((6, 4), (storage.Card.W, storage.Card.H));

        // Size menu: from 2×1; shrinking is allowed, growing into GPU 1 is not.
        var size = Item(CanvasMenu(w, storage), "Size");
        Assert.Equal("2×1", Headers(Item(size, "1 row"))[0]);
        Assert.True(Item(Item(size, "1 row"), "2×1").IsEnabled);
        Assert.False(Item(Item(size, "4 rows"), "8×4").IsEnabled);
        Assert.True(Item(Item(size, "4 rows"), "6×4").IsChecked);
        Click(Item(Item(size, "2 rows"), "4×2"));
        Assert.Equal((4, 2), (CardOf(w, "overview.storage").Card.W, CardOf(w, "overview.storage").Card.H));

        // Show another content in the same card: same place and size.
        Click(Item(Item(CanvasMenu(w, CardOf(w, "overview.storage")), "Show"), "Overviews").Items.OfType<MenuItem>().Single(i => (string)i.Header == "CPU"));
        var cpu = CardOf(w, "overview.cpu");
        Assert.Equal(new GridCard("overview.cpu", 0, 1, 4, 2), cpu.Card);
        Assert.Equal("load+temp", cpu.Variant.Name);   // responsive: a 4×2 CPU card shows load and temperature

        // Layout ▸ Blank canvas, then Default layout again.
        Click(Item(CanvasMenu(w), "Blank canvas"));
        Assert.Empty(w.Panel.Cards);
        Assert.Empty(w.Panel.SeparatorViews);
        Assert.Equal(90, w.Panel.FreeCells.Count());
        Click(Item(CanvasMenu(w), "Default layout"));
        Assert.Equal(3, CardCount(w));
        w.Close();
    });

    [Fact]
    public void A_grid_separator_line_can_be_dragged_to_another_gap() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Add horizontal line"));
        var line = Assert.Single(w.Panel.Grid.Lines!);
        Assert.Equal(1, line.Line);
        Assert.Empty(w.Panel.SeparatorViews);
        Assert.Equal(90, w.Panel.FreeCells.Count());

        var geometry = w.Panel.Geometry.Grid;
        var drawn = w.Panel.LineRect(line);
        Assert.Equal(geometry.Area.Right, drawn.Right, 2);
        double x = drawn.X + drawn.Width / 2;
        double nextGapY = geometry.Area.Y + 2 * (geometry.CellH + GridGeometry.Gap) - GridGeometry.Gap / 2;
        w.Panel.BeginLineDrag(0, PanelView.LineDrag.Move, new Point(x, drawn.Y + drawn.Height / 2));
        w.Panel.LineDragTo(new Point(x, nextGapY));
        w.Panel.DropLine();

        Assert.Equal(2, Assert.Single(w.Panel.Grid.Lines!).Line);
        Assert.Contains(w.Panel.LineGrips, grip => (string?)grip.ToolTip == "Drag to move separator");
        Assert.Equal(90, w.Panel.FreeCells.Count());
        w.Close();
    });

    [Fact]
    public void A_finite_vertical_line_can_move_up_or_down() => TestUi.Run(() =>
    {
        var geometry = CanvasGeometry.For(CellSize.Medium).Grid;
        new PanelSettings(Grid: new CardGrid([], geometry.Columns, geometry.Rows, CellSize.Medium, [
            new GridLine(false, 6, 0, 2),
        ])).Save(FilePath);
        var w = Open();
        var vertical = w.Panel.Grid.Lines!.Single(l => !l.Horizontal);
        var rect = w.Panel.LineRect(vertical);
        double pitch = w.Panel.Geometry.Grid.CellH + GridGeometry.Gap;
        int index = w.Panel.Grid.Lines!.ToList().IndexOf(vertical);

        w.Panel.BeginLineDrag(index, PanelView.LineDrag.Move, new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2));
        w.Panel.LineDragTo(new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2 + pitch));
        w.Panel.DropLine();

        vertical = w.Panel.Grid.Lines!.Single(l => !l.Horizontal);
        Assert.Equal(1, vertical.Start);
        Assert.Equal(2, vertical.Length);
        w.Close();
    });

    [Fact]
    public void Perpendicular_grid_lines_do_not_clip_each_other() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Add horizontal line"));
        Click(Item(CanvasMenu(w, CellAt(w, 5, 0)), "Add vertical line"));
        Click(Item(CanvasMenu(w, CellAt(w, 10, 0)), "Add vertical line"));

        var geometry = w.Panel.Geometry.Grid;
        var horizontal = w.Panel.Grid.Lines!.Single(l => l.Horizontal);
        var verticals = w.Panel.Grid.Lines!.Where(l => !l.Horizontal).ToArray();
        var horizontalRect = w.Panel.LineRect(horizontal);

        Assert.Equal(geometry.Area.Right, horizontalRect.Right, 2);
        Assert.All(verticals, vertical => Assert.Equal(geometry.Area.Bottom, w.Panel.LineRect(vertical).Bottom, 2));
        Assert.Equal(2, verticals.Length);
        w.Close();
    });

    [Fact]
    public void Extending_selected_line_stops_at_next_separator_without_shortening_the_other() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Add horizontal line"));
        Click(Item(CanvasMenu(w, CellAt(w, 5, 0)), "Add vertical line"));

        var lines = w.Panel.Grid.Lines!;
        int verticalIndex = lines.ToList().FindIndex(l => !l.Horizontal);
        var grip = w.Panel.LineGrips.First(g => g.Tag is CanvasTarget.Line line && line.Index == verticalIndex);
        Click(Item(CanvasMenu(w, grip), "Extend to next line or edge"));

        var geometry = w.Panel.Geometry.Grid;
        var horizontal = w.Panel.Grid.Lines!.Single(l => l.Horizontal);
        var vertical = w.Panel.Grid.Lines!.Single(l => !l.Horizontal);
        double horizontalCenter = geometry.Area.Y + horizontal.Line * (geometry.CellH + GridGeometry.Gap) - GridGeometry.Gap / 2;
        Assert.Equal(1, vertical.Length);
        Assert.Equal(w.Panel.Grid.Columns, horizontal.Length);
        Assert.Equal(horizontalCenter, w.Panel.LineRect(vertical).Bottom, 2);
        Assert.Equal(geometry.Area.Right, w.Panel.LineRect(horizontal).Right, 2);
        w.Close();
    });

    [Fact]
    public void Extending_line_without_a_crossing_reaches_the_grid_edge()
    {
        var grid = new CardGrid([], 18, 5, CellSize.Medium, [new GridLine(false, 6, 1, 1)]);

        var extended = grid.ExtendLineToNextBoundary(0);

        Assert.Equal(new GridLine(false, 6, 1, 4), Assert.Single(extended.Lines!));
    }

    [Fact]
    public void Empty_saved_separators_become_movable_gap_lines() => TestUi.Run(() =>
    {
        var geometry = CanvasGeometry.For(CellSize.ExtraSmall).Grid;
        var grid = new CardGrid([
            new(Separators.Horizontal, 0, 0, 30, 2),
            new(Separators.Horizontal, 0, 7, 30, 2),
            new(Separators.Vertical, 9, 2, 4, 5),
            new(Separators.Vertical, 22, 2, 4, 5),
        ], geometry.Columns, geometry.Rows, CellSize.ExtraSmall);
        new PanelSettings(Grid: grid, CellSize: "extraSmall").Save(FilePath);
        var w = Open();

        Assert.Empty(w.Panel.SeparatorViews);
        Assert.Empty(w.Panel.Grid.Cards);
        Assert.Equal([
            new GridLine(true, 2, 0, 30),
            new GridLine(true, 7, 0, 30),
            new GridLine(false, 13, 2, 5),
            new GridLine(false, 22, 2, 5),
        ], w.Panel.Grid.Lines);
        Assert.Equal(270, w.Panel.FreeCells.Count());

        LockItem(w).IsChecked = true;
        var saved = PanelSettings.Load(FilePath).Grid!;
        Assert.Empty(saved.Cards);
        Assert.Equal(w.Panel.Grid.Lines, saved.Lines);
        w.Close();
    });

    [Fact]
    public void Saved_reading_separators_keep_readings_without_empty_cell_placeholders() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([
            new(Separators.Horizontal, 0, 4, 18, 1, Inner: [new("sys.clock", 0, 0, 3, 1)]),
            new(Separators.Vertical, 16, 0, 2, 3, Inner: [new("temp.tctl", 0, 0, 2, 2)]),
        ])).Save(FilePath);
        var w = Open();

        Assert.Equal(2, w.Panel.SeparatorViews.Count());
        Assert.All(w.Panel.SeparatorViews, separator => Assert.Empty(separator.Children.OfType<FreeCell>()));
        Assert.Contains(w.Panel.SeparatorViews, separator => separator.Children.OfType<BarItem>().Any(item => item.Def?.Id == "sys.clock"));
        Assert.Contains(w.Panel.SeparatorViews, separator => separator.Card.Inner?.Any(reading => reading.Content == "temp.tctl") == true);
        w.Close();
    });

    [Fact]
    public void Readings_in_overview_cards_use_the_canvas_cells_and_resize_like_cards() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 8, 5)])).Save(FilePath);
        var w = Open();
        var cpu = CardOf(w, "overview.cpu");
        Assert.Equal("head", cpu.Variant.Name);
        Assert.Equal(1, cpu.Scale);
        Assert.Equal(16, cpu.InnerCells.Count);   // 2×4 right of the head + 8 in row 5, each a canvas cell
        var g = w.Panel.Geometry.Grid;
        Assert.All(cpu.Children.OfType<FreeCell>(), f => Assert.Equal(g.CellW, f.Width, 3));

        // click a free cell: the readings; VRM goes there 2×1
        var cell = cpu.Children.OfType<FreeCell>().First(f => f.Tag is CanvasTarget.InnerCell(_, 6, 0));
        Assert.DoesNotContain("Empty", Headers(w.AddMenuFor(cell)!));
        Click(Item(Item(w.AddMenuFor(cell)!, "Temperatures"), "VRM"));
        cpu = CardOf(w, "overview.cpu");
        Assert.Equal([new GridCard("temp.vrm", 6, 0, 2, 1)], cpu.Card.Inner!);
        Assert.Equal(14, cpu.InnerCells.Count);
        Assert.Equal(2, cpu.InnerViews[0].Card.W);

        // its grips: drag the bottom edge down two rows → 2×3; over the head → refused
        var vrm = cpu.InnerViews[0];
        var inner = new GridGeometry(g.Rect(cpu.Card), 8, 5);
        w.Panel.BeginResize(cpu, ResizeEdge.Bottom, 0);
        w.Panel.ResizeTo(new Point(inner.Rect(6, 0, 2, 3).X + 20, inner.Rect(6, 0, 2, 3).Bottom));
        w.Panel.DropResize();
        Assert.Equal(new GridCard("temp.vrm", 6, 0, 2, 3), CardOf(w, "overview.cpu").Card.Inner![0]);
        w.Panel.BeginResize(CardOf(w, "overview.cpu"), ResizeEdge.Left, 0);
        w.Panel.ResizeTo(new Point(inner.Rect(4, 0, 1, 1).X, inner.Rect(4, 0, 1, 1).Y + 10));
        w.Panel.DropResize();
        Assert.Equal(new GridCard("temp.vrm", 6, 0, 2, 3), CardOf(w, "overview.cpu").Card.Inner![0]);

        // Canvas on it: change, then Empty; lock: kept, free cells hidden
        Click(Item(Item(CanvasMenu(w, CardOf(w, "overview.cpu").InnerViews[0]), "Fans"), "AIO pump"));
        Assert.Equal("fan.aio", CardOf(w, "overview.cpu").Card.Inner![0].Content);
        Click(Item(Item(w.AddMenuFor(CardOf(w, "overview.cpu").Children.OfType<FreeCell>().First(f => f.Tag is CanvasTarget.InnerCell(_, 0, 4)))!, "Temperatures"), "CPU Tctl"));
        Click(Item(CanvasMenu(w, CardOf(w, "overview.cpu").InnerViews[1]), "Empty"));
        LockItem(w).IsChecked = true;
        var after = Open();
        var locked = CardOf(after, "overview.cpu");
        Assert.Empty(locked.Children.OfType<FreeCell>());
        Assert.Equal([new GridCard("fan.aio", 6, 0, 2, 3)], locked.Card.Inner!);
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void Clicking_an_empty_placeholder_opens_what_can_go_there() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 8, 5, Inner: [new("temp.vrm", 6, 0, 2, 2)])])).Save(FilePath);
        var w = Open();

        // a free cell of the canvas: the card catalogue at once, and a pick places the card there
        var menu = w.AddMenuFor(CellAt(w, 10, 1));
        Assert.NotNull(menu);
        Assert.Contains("Temperatures", Headers(menu!));
        Assert.DoesNotContain("Add card", Headers(menu!));
        Click(Item(Item(menu!, "Temperatures"), "CPU Tctl"));
        var tctl = CardOf(w, "temp.tctl");
        Assert.Equal((10, 1), (tctl.Card.Col, tctl.Card.Row));

        // an empty placeholder inside the CPU card: the readings; a filled one or a card itself opens nothing
        var cpu = CardOf(w, "overview.cpu");
        var slotMenu = w.AddMenuFor(cpu.Children.OfType<FreeCell>().First());
        Assert.NotNull(slotMenu);
        Click(Item(Item(slotMenu!, "Fans"), "AIO pump"));
        cpu = CardOf(w, "overview.cpu");
        Assert.Contains(cpu.InnerViews, v => v.Card.Content == "fan.aio");
        Assert.Null(w.AddMenuFor(cpu.InnerViews[0]));
        Assert.Null(w.AddMenuFor(cpu));

        // locked: clicks open nothing
        var free = CellAt(w, 12, 1);
        LockItem(w).IsChecked = true;
        Assert.Null(w.AddMenuFor(free));
        w.Close();
    });

    [Fact]
    public void Head_stats_of_cpu_and_gpu_cards_are_placeholders() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 6, 4), new("overview.gpu1", 6, 0, 6, 4), new("overview.gpu2", 12, 0, 4, 3)])).Save(FilePath);
        var w = Open();
        Assert.Equal(3, CardVisuals.HeadSlots(CardOf(w, "overview.cpu")).Count());
        Assert.Equal(5, CardVisuals.HeadSlots(CardOf(w, "overview.gpu1")).Count());
        Assert.Equal(2, CardVisuals.HeadSlots(CardOf(w, "overview.gpu2")).Count());   // the gauge variant: temperature, power

        // a click on POWER (stat 1) opens the readings; Fans ▸ AIO pump shows the AIO pump there
        var power = CardVisuals.HeadSlots(CardOf(w, "overview.cpu")).ElementAt(1);
        var menu = w.AddMenuFor(power);
        Assert.NotNull(menu);
        Assert.Contains("Default (CPU package)", Headers(menu!));
        Click(Item(Item(menu!, "Fans"), "AIO pump"));
        var cpu = CardOf(w, "overview.cpu");
        Assert.Equal("fan.aio", cpu.Card.HeadAt(1));
        Assert.Contains(cpu.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<StatTile>(), t => t.Def!.Id == "fan.aio");

        // right-click ▸ Canvas on the RAM stat: the same readings; choose GPU 1 VRAM
        var ram = CardVisuals.HeadSlots(cpu).ElementAt(2);
        Assert.Equal("CPU stat", (string)CanvasMenu(w, ram).Items.OfType<MenuItem>().First().Header);
        Click(Item(Item(CanvasMenu(w, ram), "Memory"), "GPU 1 VRAM used"));
        Assert.Equal("gpu1.vram", CardOf(w, "overview.cpu").Card.HeadAt(2));

        // lock: kept after a restart; unlock and put POWER back to its default
        LockItem(w).IsChecked = true;
        var after = Open();
        Assert.Equal(["temp.cpu", "fan.aio", "gpu1.vram"], Enumerable.Range(0, 3).Select(i => CardOf(after, "overview.cpu").Card.HeadAt(i)));
        LockItem(after).IsChecked = false;
        Click(Item(CanvasMenu(after, CardVisuals.HeadSlots(CardOf(after, "overview.cpu")).ElementAt(1)), "Default (CPU package)"));
        Assert.Equal("cpu.power", CardOf(after, "overview.cpu").Card.HeadAt(1));

        // Empty clears a stat: a dashed placeholder while unlocked (click it to fill it again), nothing once locked
        Assert.Empty(CardOf(after, "overview.cpu").Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<FreeCell>());
        Click(Item(after.AddMenuFor(CardVisuals.HeadSlots(CardOf(after, "overview.cpu")).ElementAt(0))!, "Empty"));
        var cleared = CardOf(after, "overview.cpu");
        Assert.Equal(HeadStats.Cleared, cleared.Card.HeadAt(0));
        Assert.Single(cleared.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<FreeCell>());
        Assert.DoesNotContain(cleared.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<TextBlock>(), t => t.Text == "CPU TEMP");
        Assert.True(Item(after.AddMenuFor(CardVisuals.HeadSlots(cleared).ElementAt(0))!, "Empty").IsChecked);
        LockItem(after).IsChecked = true;
        var third = Open();
        Assert.Equal(HeadStats.Cleared, CardOf(third, "overview.cpu").Card.HeadAt(0));
        Assert.Empty(CardOf(third, "overview.cpu").Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<FreeCell>());
        third.Close();
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void Drive_overview_has_editable_3_by_7_slots_and_persists_readings() => TestUi.Run(() =>
    {
        var w = Open();
        Click(CellSizeItem(w, "Extra small"));
        Click(Item(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Overviews"), "Drive overview (3×7)"));
        Refresh(w);
        var bindingFrame = new DispatcherFrame();
        w.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => bindingFrame.Continue = false));
        Dispatcher.PushFrame(bindingFrame);
        var card = CardOf(w, "overview.drives");
        Assert.Equal((3, 7), (card.Card.W, card.Card.H));
        var slots = CardVisuals.HeadSlots(card).ToArray();
        Assert.Equal(21, slots.Length);
        var geometry = w.Panel.Geometry.Grid;
        Assert.All(slots, slot =>
        {
            Assert.Equal(geometry.CellW, slot.Width, 2);
            Assert.Equal(geometry.CellH, slot.Height, 2);
        });
        Assert.Equal(geometry.CellW + GridGeometry.Gap, Canvas.GetLeft(slots[1]) - Canvas.GetLeft(slots[0]), 2);
        Assert.Equal(geometry.CellH + GridGeometry.Gap, Canvas.GetTop(slots[3]) - Canvas.GetTop(slots[0]), 2);
        var defaults = card.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<BarItem>().ToArray();
        Assert.Equal([
            "drive1.used", "drive1.free", "drive1.temp", "drive1.read", "drive1.write",
            "drive2.used", "drive2.free", "drive2.temp", "drive2.read", "drive2.write",
        ], defaults.Select(item => item.Def!.Id));
        Assert.All(defaults, item =>
        {
            Assert.Same(((MainViewModel)w.Panel.DataContext).Snapshot, item.Snapshot);
        });
        var viewModel = (MainViewModel)w.Panel.DataContext;
        var updatedSnapshot = viewModel.Snapshot with { Drive1 = new DriveReading(UsedPercent: 73) };
        viewModel.Snapshot = updatedSnapshot;
        Assert.All(defaults, item => Assert.Same(updatedSnapshot, item.Snapshot));
        Assert.Contains(defaults[0].Children.OfType<TextBlock>().Single().Inlines.OfType<Run>(),
            run => run.Text.StartsWith("73"));
        Assert.Equal(11, card.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<FreeCell>().Count());
        Click(Item(Item(w.AddMenuFor(slots[0])!, "Storage"), "990 PRO read"));
        card = CardOf(w, "overview.drives");
        Assert.Equal("drive1.read", card.Card.HeadAt(0));
        Assert.Contains(card.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<BarItem>(), item => item.Def?.Id == "drive1.read");
        Click(Item(Item(Item(CanvasMenu(w, card), "Size"), "7 rows"), "9×7"));
        card = CardOf(w, "overview.drives");
        Click(Item(Item(Item(CanvasMenu(w, card), "Size"), "7 rows"), "3×7"));
        card = CardOf(w, "overview.drives");
        Assert.Equal((3, 7), (card.Card.W, card.Card.H));
        Assert.Equal("drive1.read", card.Card.HeadAt(0));
        Click(Item(w.AddMenuFor(CardVisuals.HeadSlots(card).ElementAt(1))!, "Empty"));
        card = CardOf(w, "overview.drives");
        Assert.Equal(HeadStats.Cleared, card.Card.HeadAt(1));
        var lastSlot = CardVisuals.HeadSlots(card).Last();
        Click(Item(Item(w.AddMenuFor(lastSlot)!, "Temperatures"), "MP700 PRO"));
        Assert.Equal("drive2.temp", CardOf(w, "overview.drives").Card.HeadAt(20));
        LockItem(w).IsChecked = true;
        var after = Open();
        var saved = CardOf(after, "overview.drives");
        Assert.Equal("drive1.read", saved.Card.HeadAt(0));
        Assert.Equal(HeadStats.Cleared, saved.Card.HeadAt(1));
        Assert.Equal("drive2.temp", saved.Card.HeadAt(20));
        Assert.Empty(saved.Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<FreeCell>());
        after.Close();
        w.Close();
    });

    static IEnumerable<DependencyObject> Descendants(DependencyObject d) =>
        new[] { d }.Concat(LogicalTreeHelper.GetChildren(d).OfType<DependencyObject>().SelectMany(Descendants));

    [Fact]
    public void Layout_presets_replace_the_layout_and_are_saved_on_lock() => TestUi.Run(() =>
    {
        var w = Open();
        var presets = Item(CanvasMenu(w), "Layout presets");
        Assert.True(presets.IsEnabled);
        Assert.Equal(LayoutPresets.All.Select(p => p.Name), Headers(presets));
        Assert.All(presets.Items.OfType<MenuItem>(), i => Assert.False(string.IsNullOrWhiteSpace(i.ToolTip as string)));

        // AI server: its bars and cards at once
        Click(Item(Item(CanvasMenu(w), "Layout presets"), "AI server"));
        var ai = LayoutPresets.All.Single(p => p.Id == "ai-server");
        var aiGrid = ai.On(CellSize.Medium);
        Assert.Equal(aiGrid.Cards.Select(c => (c.Content, c.Col, c.Row, c.W, c.H)), w.Panel.Cards.Select(c => (c.Card.Content, c.Card.Col, c.Card.Row, c.Card.W, c.Card.H)));
        Assert.Equal(aiGrid.Cards[0].Inner, w.Panel.Cards.First().Card.Inner);   // the header separator's readings

        // Overclocking: a separator at the top and one at the bottom, three overviews between them; kept after lock and restart
        Click(Item(Item(CanvasMenu(w), "Layout presets"), "Overclocking"));
        Assert.Equal([0, 4], w.Panel.SeparatorViews.Select(v => v.Card.Row));
        Assert.Equal(["overview.cpu", "overview.gpu1", "overview.gpu2"], w.Panel.Cards.Where(c => !c.Card.IsSeparator).Select(c => c.Card.Content));
        LockItem(w).IsChecked = true;
        var after = Open();
        Assert.Equal(["overview.cpu", "overview.gpu1", "overview.gpu2"], after.Panel.Cards.Where(c => !c.Card.IsSeparator).Select(c => c.Card.Content));
        var footer = after.Panel.Grid.Cards.Single(c => c.IsSeparator && c.Row == 4);
        Assert.Equal("gpu2.limit", footer.Inner!.Single(r => r.Covers(12, 0)).Content);   // 5th of 6, columns 13–15

        // locked: disabled
        Assert.False(Item(CanvasMenu(after), "Layout presets").IsEnabled);
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void Cards_are_resized_from_their_edges_and_corners() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 5, 2, 2, 2), new("temp.vrm", 10, 2, 2, 2)])).Save(FilePath);
        var w = Open();
        var g = w.Panel.Geometry.Grid;
        Assert.Equal(8 * 2, w.Panel.Grips.Count());   // eight grips per card while unlocked
        Point Line(int col, int row) => new(g.Area.X + col * (g.CellW + 6) - 3, g.Area.Y + row * (g.CellH + 6) - 3);

        // Right edge two columns further: 4×2.
        w.Panel.BeginResize(CardOf(w, "temp.tctl"), ResizeEdge.Right);
        w.Panel.ResizeTo(Line(9, 0));
        w.Panel.DropResize();
        Assert.Equal(new GridCard("temp.tctl", 5, 2, 4, 2), CardOf(w, "temp.tctl").Card);

        // Top-left corner up and left by one: the card moves and grows.
        w.Panel.BeginResize(CardOf(w, "temp.tctl"), ResizeEdge.Left | ResizeEdge.Top);
        w.Panel.ResizeTo(Line(4, 1));
        w.Panel.DropResize();
        Assert.Equal(new GridCard("temp.tctl", 4, 1, 5, 3), CardOf(w, "temp.tctl").Card);

        // Right edge over temp.vrm: refused, the card keeps its size.
        w.Panel.BeginResize(CardOf(w, "temp.tctl"), ResizeEdge.Right);
        w.Panel.ResizeTo(Line(12, 0));
        w.Panel.DropResize();
        Assert.Equal(new GridCard("temp.tctl", 4, 1, 5, 3), CardOf(w, "temp.tctl").Card);

        // Locked: no grips.
        LockItem(w).IsChecked = true;
        Assert.Empty(w.Panel.Grips);
        w.Close();
    });

    [Fact]
    public void Legacy_reading_separators_remain_editable_without_empty_cell_placeholders() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([
            new("overview.cpu", 0, 0, 6, 5),
            new(Separators.Horizontal, 6, 0, 10, 1, Inner: [new("sys.clock", 0, 0, 4, 1)]),
            new(Separators.Vertical, 16, 2, 2, 3, Inner: [new("temp.tctl", 0, 0, 2, 2)]),
        ])).Save(FilePath);
        var w = Open();
        Assert.Equal((18, 5), (w.Panel.Geometry.Grid.Columns, w.Panel.Geometry.Grid.Rows));

        var sep = w.Panel.SeparatorViews.Single(separator => separator.Card.IsHorizontal);
        Assert.Equal(new GridCard(Separators.Horizontal, 6, 0, 10, 1), sep.Card with { Inner = null });
        Assert.Empty(sep.Children.OfType<FreeCell>());
        Assert.Equal("sys.clock", sep.Children.OfType<BarItem>().Single().Def!.Id);
        Assert.Equal(2, w.Panel.SeparatorViews.Count());

        // Existing readings and their old separator containers remain usable.
        var g = w.Panel.Geometry.Grid;
        var four = g.Rect(sep.Card.Col, 0, 4, 1);
        w.Panel.BeginResize(sep, ResizeEdge.Right, 0);
        w.Panel.ResizeTo(new Point(four.Right - 2, four.Y + 10));
        w.Panel.DropResize();
        Assert.Equal([new GridCard("sys.clock", 0, 0, 4, 1)], w.Panel.SeparatorViews.Single(separator => separator.Card.IsHorizontal).Card.Inner);

        w.Panel.BeginDrag(w.Panel.SeparatorViews.Single(separator => separator.Card.IsHorizontal));
        w.Panel.PreviewAt(6, 4);
        w.Panel.DropCard();
        Assert.Equal((6, 4), (w.Panel.SeparatorViews.Single(separator => separator.Card.IsHorizontal).Card.Col, w.Panel.SeparatorViews.Single(separator => separator.Card.IsHorizontal).Card.Row));
        Assert.Equal([new GridCard("temp.tctl", 0, 0, 2, 2)], w.Panel.SeparatorViews.Single(x => !x.Card.IsHorizontal).Card.Inner);

        // A separator's menu: its name, Size and Remove (no Show).
        Assert.Equal(["Horizontal separator", "Fill with", "Clear readings", "Size", "Plain (no colour line)", "Duplicate", "Remove", "Panel menu…"], Headers(CanvasMenu(w, w.Panel.SeparatorViews.First())).Take(8));

        // Plain: the colour line goes, the readings stay
        static int Lines(CardView v) => v.Children.OfType<System.Windows.Shapes.Rectangle>().Count(r => r.Fill is System.Windows.Media.LinearGradientBrush);
        Assert.Equal(1, Lines(w.Panel.SeparatorViews.First()));
        Click(Item(CanvasMenu(w, w.Panel.SeparatorViews.First()), "Plain (no colour line)"));
        Assert.True(w.Panel.SeparatorViews.First().Card.Plain);
        Assert.Equal(0, Lines(w.Panel.SeparatorViews.First()));
        Assert.Equal("sys.clock", w.Panel.SeparatorViews.First().Children.OfType<BarItem>().Single().Def!.Id);
        Assert.True(Item(CanvasMenu(w, w.Panel.SeparatorViews.First()), "Plain (no colour line)").IsChecked);

        // Lock and restart: legacy readings are retained, with no free-cell placeholders.
        LockItem(w).IsChecked = true;
        var after = Open();
        Assert.Equal(2, after.Panel.SeparatorViews.Count());
        Assert.All(after.Panel.SeparatorViews, s => Assert.Empty(s.Children.OfType<FreeCell>()));
        Assert.Equal("sys.clock", after.Panel.SeparatorViews.First().Children.OfType<BarItem>().Single().Def!.Id);
        Assert.Null(PanelSettings.Load(FilePath).Bars);   // saved as separators, no bars
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void Bars_saved_by_the_previous_version_become_separators() => TestUi.Run(() =>
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """
            { "locked": true, "gridVersion": 2, "cellSize": "medium",
              "bars": { "header": true, "side": "Right", "headerItems": [ { "id": "sys.clock", "col": 15, "w": 3 } ] },
              "grid": { "cards": [ { "content": "temp.tctl", "col": 0, "row": 0, "w": 2, "h": 2 } ] } }
            """);
        var w = Open();
        var seps = w.Panel.SeparatorViews.Select(v => v.Card).ToList();
        Assert.Equal(new GridCard(Separators.Horizontal, 0, 0, 18, 1), seps[0] with { Inner = null });
        Assert.Equal([new GridCard("sys.clock", 15, 0, 3, 1)], seps[0].Inner);
        Assert.Single(seps);
        Assert.Equal([new GridLine(false, 16, 1, 4)], w.Panel.Grid.Lines);
        Assert.Equal(new GridCard("temp.tctl", 0, 1, 2, 2), CardOf(w, "temp.tctl").Card);   // moved past the header
        w.Close();
    });

    [Fact]
    public void A_right_click_shows_only_the_options_of_what_it_hits() => TestUi.Run(() =>
    {
        var w = Open();
        // Background: the panel menu, grouped: lock and undo, Layout, Display, Screen, then the app.
        Assert.Equal(["Lock panel", "Undo", "Redo", "Layout", "Display", "Screen", "Restart panel", "Restart sensor service", "Reset panel", "Close panel"], Headers(CanvasMenu(w)));
        Assert.Equal(["Default layout", "Blank canvas", "Layout presets", "My layouts", "Create overview from zone", "My overviews", "Fill empty space with", "Flip layout", "Cell size", "Margin"], Headers(Item(CanvasMenu(w), "Layout")));
        Assert.Equal(["Brightness", "Temperatures in °F", "Network in Mbit/s", "24-hour clock", "Show peak markers", "Show edit outlines"], Headers(Item(CanvasMenu(w), "Display")));
        Assert.Equal(["Move to monitor", "Identify monitors", "Rotate screen", "Turn panel left on portrait screens"], Headers(Item(CanvasMenu(w), "Screen")));

        // Free cell: its own menu, the catalogue groups straight in it, the lines, then the way to the panel menu.
        var cell = Headers(CanvasMenu(w, CellAt(w, 0, 0)));
        Assert.Equal("Free cell", cell[0]);
        Assert.Contains("Overviews", cell);
        Assert.Equal(["Add horizontal line", "Add vertical line", "Panel menu…"], cell.TakeLast(3));
        Assert.DoesNotContain("Lock panel", cell);

        // Card: only its own options.
        Click(Item(CanvasMenu(w), "Default layout"));
        Assert.Equal(["GPU 1 card", "Show", "Rename labels…", "Show total memory (11.6 / 64 GB)", "Size", "Plain (no background)", "Duplicate", "Remove", "Panel menu…"], Headers(CanvasMenu(w, CardOf(w, "overview.gpu1"))));

        // Its load gauge: only the gauge's options.
        var gaugeMenu = CanvasMenu(w, Gauges(CardOf(w, "overview.gpu1")).Single());
        Assert.Equal(["GPU 1 load gauge", "Gauge style", "Panel menu…"], Headers(gaugeMenu));
        Assert.Equal(["Ring", "Bar", "Rings on every card", "Bars on every card"], Headers(Item(gaugeMenu, "Gauge style")));

        // Locked: the panel menu wherever the right-click lands.
        LockItem(w).IsChecked = true;
        Assert.Equal("Lock panel", Headers(CanvasMenu(w, CardOf(w, "overview.gpu1")))[0]);
        LockItem(w).IsChecked = false;

        // A reading in a separator: "Placeholder", the reading groups, Empty.
        var header = w.Panel.SeparatorViews.Single();
        var uptime = header.Children.OfType<BarItem>().First();
        var bar = Headers(CanvasMenu(w, uptime));
        Assert.Equal("Placeholder", bar[0]);
        Assert.Contains("Other", bar);
        Assert.Contains("Empty", bar);
        Click(Item(CanvasMenu(w, uptime), "Empty"));
        Assert.DoesNotContain(w.Panel.Grid.Cards[0].Inner!, r => r.Content == "sys.uptime");
        w.Close();
    });

    [Fact]
    public void Adding_where_not_even_2x1_fits_does_nothing() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(Item(CanvasMenu(w, CellAt(w, 17, 0)), "Temperatures"), "CPU Tctl"));
        Assert.Empty(w.Panel.Cards);
        Click(Item(Item(CanvasMenu(w, CellAt(w, 16, 4)), "Temperatures"), "CPU Tctl"));
        Assert.Equal(new GridCard("temp.tctl", 16, 4, 2, 1), w.Panel.Cards.Single().Card);   // fell back to 2×1
        Assert.Equal("line", w.Panel.Cards.Single().Variant.Name);
        w.Close();
    });

    [Fact]
    public void A_grid_saved_on_the_former_large_cells_is_converted_once() => TestUi.Run(() =>
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """
            { "locked": true, "bars": { "header": true },
              "grid": { "cards": [ { "content": "overview.cpu", "col": 0, "row": 0, "w": 3, "h": 2 },
                                   { "content": "fan.aio", "col": 0, "row": 2, "w": 1, "h": 1 } ] } }
            """);
        var w = Open();
        Assert.Equal(new GridCard("overview.cpu", 0, 1, 6, 3), CardOf(w, "overview.cpu").Card);   // under the header separator
        Assert.Equal(new GridCard("fan.aio", 0, 4, 2, 1), CardOf(w, "fan.aio").Card);   // rows scaled to the 4 rows under the header
        lock (PcStatDisplay.Services.Log.Recent) Assert.Contains(PcStatDisplay.Services.Log.Recent, l => l.Contains("former 9 × 3"));

        // Unlock and lock again: saved with the new cell version, so a restart doesn't convert again.
        LockItem(w).IsChecked = false;
        LockItem(w).IsChecked = true;
        Assert.Contains("gridVersion", File.ReadAllText(FilePath));
        var again = Open();
        Assert.Equal(new GridCard("overview.cpu", 0, 1, 6, 3), CardOf(again, "overview.cpu").Card);
        foreach (var x in new[] { w, again }) x.Close();
    });

    [Fact]
    public void Dragging_a_card_moves_it_only_where_it_fits() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2), new("temp.vrm", 2, 0, 2, 2)])).Save(FilePath);
        var w = Open();

        // Onto temp.vrm: refused, the card stays.
        w.Panel.BeginDrag(CardOf(w, "temp.tctl"));
        w.Panel.PreviewAt(2, 0);
        w.Panel.DropCard();
        Assert.Equal((0, 0), (CardOf(w, "temp.tctl").Card.Col, CardOf(w, "temp.tctl").Card.Row));

        // Onto a free cell: moved.
        w.Panel.BeginDrag(CardOf(w, "temp.tctl"));
        w.Panel.PreviewAt(5, 2);
        w.Panel.DropCard();
        Assert.Equal((5, 2), (CardOf(w, "temp.tctl").Card.Col, CardOf(w, "temp.tctl").Card.Row));
        w.Close();
    });

    [Fact]
    public void Lock_saves_and_a_restart_while_unlocked_shows_the_last_locked_grid() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(CanvasMenu(w), "Default layout"));
        Click(Item(CanvasMenu(w, CardOf(w, "overview.gpu2")), "Remove"));
        Assert.Equal(2, CardCount(w));

        // Not locked yet: a restart shows the blank canvas again.
        var before = Open();
        Assert.Empty(before.Panel.Cards);
        before.Close();

        // Lock: saved. A restart shows the edited grid, locked: no free cells, no card menus, Layout disabled.
        LockItem(w).IsChecked = true;
        Assert.True(PanelSettings.Load(FilePath).Locked);
        var after = Open();
        Assert.True(after.Panel.Locked);
        Assert.Equal(2, CardCount(after));
        Assert.Empty(after.Panel.FreeCells);
        // Locked: Canvas on a card shows no card actions, and the layout and bar items are disabled.
        var lockedCanvas = CanvasMenu(after, after.Panel.Cards.First());
        Assert.Equal("Lock panel", Headers(lockedCanvas)[0]);
        Assert.True(LockItem(after).IsChecked);
        Assert.False(Item(lockedCanvas, "Default layout").IsEnabled);
        Assert.False(Item(lockedCanvas, "Cell size").IsEnabled);

        // Unlock, change, restart without locking: the last locked grid comes back, unlocked.
        LockItem(after).IsChecked = false;
        Assert.Equal(24, after.Panel.FreeCells.Count());   // GPU 2's 6×4 cells
        Click(Item(CanvasMenu(after), "Blank canvas"));
        var again = Open();
        Assert.False(again.Panel.Locked);
        Assert.Equal(2, CardCount(again));
        Assert.Single(again.Panel.SeparatorViews);   // the header bar was saved too
        foreach (var x in new[] { w, after, again }) x.Close();
    });

    [Fact]
    public void Reset_puts_everything_back_to_the_defaults() => TestUi.Run(() =>
    {
        new PanelSettings(Locked: true, Monitor: new SavedMonitor(@"\\.\DISPLAY2", -1920, 0, 1920, 1080),
            Position: new SavedPoint(-1900, 20), PortraitTurnLeft: true,
            Orientations: [new SavedOrientation("path", @"\\.\DISPLAY3", 1)], Grid: CardGrid.Empty).Save(FilePath);
        var w = Open();
        Assert.True(w.Panel.Locked);
        Assert.Empty(w.Panel.Cards);

        // Enabled while locked; the second click in the submenu resets.
        var reset = Item(w.ContextMenu, "Reset panel");
        Open(w.ContextMenu);
        Assert.True(reset.IsEnabled);
        Click(Item(reset, "Reset layout, position and settings"));

        Assert.Equal(PanelSettings.Default, PanelSettings.Load(FilePath));
        Assert.False(w.Panel.Locked);
        Assert.Empty(w.Panel.Cards);   // the blank canvas
        Assert.Equal(90, w.Panel.FreeCells.Count());
        var restarted = Open();
        Assert.Empty(restarted.Panel.Cards);
        foreach (var x in new[] { w, restarted }) x.Close();
    });

    [Fact]
    public void A_saved_grid_with_unknown_or_overlapping_cards_drops_them() => TestUi.Run(() =>
    {
        var grid = new CardGrid([new("from.a.newer.version", 0, 0, 1, 1), new("temp.tctl", 1, 0, 2, 1), new("temp.vrm", 2, 0, 1, 1)]);
        new PanelSettings(Locked: true, Grid: grid).Save(FilePath);
        var w = Open();
        Assert.Equal(["temp.tctl"], w.Panel.Cards.Select(c => c.Card.Content));
        w.Close();
    });

    static MenuItem CellSizeItem(MainWindow w, string label) => Item(Item(CanvasMenu(w), "Cell size"), label);

    [Fact]
    public void Cell_size_rebuilds_the_placeholders_and_is_saved_on_lock() => TestUi.Run(() =>
    {
        var w = Open();
        Assert.Equal(["Extra small", "Small", "Medium", "Large", "Extra large"], Headers(Item(CanvasMenu(w), "Cell size")));
        Assert.True(CellSizeItem(w, "Medium").IsChecked);

        // Large on the blank canvas: 14 × 4 larger placeholders over the whole surface (no bars).
        Click(CellSizeItem(w, "Large"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        Assert.Equal((14, 4), (w.Panel.Geometry.Grid.Columns, w.Panel.Geometry.Grid.Rows));
        Assert.Equal(56, w.Panel.FreeCells.Count());
        Assert.All(w.Panel.FreeCells, f => Assert.True(f.Width >= 80 && f.Height >= 80, $"{f.Width} × {f.Height}"));
        Assert.True(CellSizeItem(w, "Large").IsChecked);
        Assert.False(CellSizeItem(w, "Medium").IsChecked);

        // A reading added on Large cells takes its converted default size (2×2).
        Click(Item(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Temperatures"), "CPU Tctl"));
        Assert.Equal((2, 2), (CardOf(w, "temp.tctl").Card.W, CardOf(w, "temp.tctl").Card.H));

        // Not saved until locked: a restart shows Medium.
        var before = Open();
        Assert.Equal(CellSize.Medium, before.Panel.Geometry.Grid.Size);
        before.Close();

        // Lock, restart: Large kept, with the card, and checked in the menu (disabled while locked).
        LockItem(w).IsChecked = true;
        Assert.Contains("\"cellSize\": \"large\"", File.ReadAllText(FilePath));
        var after = Open();
        Assert.Equal(CellSize.Large, after.Panel.Geometry.Grid.Size);
        Assert.Equal(new GridCard("temp.tctl", 0, 0, 2, 2) { CellSize = CellSize.Large }, CardOf(after, "temp.tctl").Card);
        Assert.False(Item(CanvasMenu(after), "Cell size").IsEnabled);
        Assert.True(CellSizeItem(after, "Large").IsChecked);
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void Cards_are_converted_when_the_cell_size_changes() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        Click(CellSizeItem(w, "Large"));
        Assert.Equal(new GridCard("temp.tctl", 0, 0, 2, 2) { CellSize = CellSize.Large }, CardOf(w, "temp.tctl").Card);
        Assert.Equal((14, 4), (w.Panel.Geometry.Grid.Columns, w.Panel.Geometry.Grid.Rows));
        lock (PcStatDisplay.Services.Log.Recent) Assert.Contains(PcStatDisplay.Services.Log.Recent, l => l.Contains("from Medium to Large"));

        // The smallest card on Small cells is 3×2: the Size menu starts there.
        Click(CellSizeItem(w, "Small"));
        var size = Item(CanvasMenu(w, CardOf(w, "temp.tctl")), "Size");
        Assert.Equal("2 rows", (string)size.Items.OfType<MenuItem>().First().Header);
        Assert.Equal("3×2", (string)size.Items.OfType<MenuItem>().First().Items.OfType<MenuItem>().First().Header);
        w.Close();
    });

    [Fact]
    public void Default_layout_and_presets_keep_the_cell_size() => TestUi.Run(() =>
    {
        var w = Open();
        Click(CellSizeItem(w, "Large"));
        Click(Item(CanvasMenu(w), "Default layout"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        Assert.NotEmpty(w.Panel.Cards);
        Assert.All(w.Panel.Cards, c => Assert.True(w.Panel.Grid.InBounds(c.Card), $"{c.Card}"));
        Click(Item(Item(CanvasMenu(w), "Layout presets"), "Gaming"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        Assert.NotEmpty(w.Panel.Cards);
        Click(Item(CanvasMenu(w), "Blank canvas"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        w.Close();
    });

    [Fact]
    public void Settings_without_or_with_an_unknown_cell_size_load_on_Medium() => TestUi.Run(() =>
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """
            { "locked": true, "gridVersion": 2, "bars": { "header": true },
              "grid": { "cards": [ { "content": "temp.tctl", "col": 16, "row": 3, "w": 2, "h": 1 } ] } }
            """);
        var w = Open();
        Assert.Equal(CellSize.Medium, w.Panel.Geometry.Grid.Size);
        Assert.Equal(new GridCard("temp.tctl", 16, 4, 2, 1), CardOf(w, "temp.tctl").Card);   // moved past the header separator
        w.Close();

        File.WriteAllText(FilePath, """
            { "locked": true, "gridVersion": 2, "cellSize": "huge", "grid": { "cards": [] } }
            """);
        var unknown = Open();
        Assert.Equal(CellSize.Medium, unknown.Panel.Geometry.Grid.Size);
        lock (PcStatDisplay.Services.Log.Recent) Assert.Contains(PcStatDisplay.Services.Log.Recent, l => l.Contains("Unknown cell size \"huge\""));
        unknown.Close();
    });

    [Fact]
    public void Cards_beyond_the_Medium_grid_load_on_Small_cells() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 20, 4, 3, 2)]), CellSize: "small").Save(FilePath);
        var w = Open();
        Assert.Equal(CellSize.Small, w.Panel.Geometry.Grid.Size);
        Assert.Equal(new GridCard("temp.tctl", 20, 4, 3, 2) { CellSize = CellSize.Small }, CardOf(w, "temp.tctl").Card);
        w.Close();
    });

    [Fact]
    public void A_card_can_be_plain() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        static Border Box(CardView c) => c.Children.OfType<Border>().First();
        Assert.NotEqual(System.Windows.Media.Brushes.Transparent, Box(CardOf(w, "temp.tctl")).Background);

        // Canvas ▸ card ▸ Plain: no background, border or tint; still a card that can be dragged and resized
        var plain = Item(CanvasMenu(w, CardOf(w, "temp.tctl")), "Plain (no background)");
        Assert.False(plain.IsChecked);
        Click(plain);
        var card = CardOf(w, "temp.tctl");
        Assert.True(card.Card.Plain);
        Assert.Equal(System.Windows.Media.Brushes.Transparent, Box(card).Background);
        Assert.Equal(System.Windows.Media.Brushes.Transparent, Box(card).BorderBrush);
        Assert.True(Item(CanvasMenu(w, card), "Plain (no background)").IsChecked);
        Assert.NotEmpty(w.Panel.Grips);

        // saved on lock; written only when set
        LockItem(w).IsChecked = true;
        Assert.Contains("\"plain\": true", File.ReadAllText(FilePath));
        var after = Open();
        Assert.True(CardOf(after, "temp.tctl").Card.Plain);

        // back to the usual style
        LockItem(after).IsChecked = false;
        Click(Item(CanvasMenu(after, CardOf(after, "temp.tctl")), "Plain (no background)"));
        Assert.False(CardOf(after, "temp.tctl").Card.Plain);
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void A_card_can_be_duplicated() => TestUi.Run(() =>
    {
        var head = new List<string?> { "temp.vrm" };
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 8, 4, null, head, [new("temp.tctl", 6, 0, 2, 2)]) { Plain = true }])).Save(FilePath);
        var w = Open();
        Click(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Duplicate"));
        var copies = w.Panel.Cards.Where(c => c.Card.Content == "overview.cpu").Select(c => c.Card).ToList();
        Assert.Equal(2, copies.Count);
        Assert.Equal((8, 0), (copies[1].Col, copies[1].Row));   // the first place of the same size after the original
        Assert.Equal(copies[0] with { Col = 8 }, copies[1]);       // same size, style, head stats and readings
        // no room for a third 8×4 card on the 18 × 5 grid: Duplicate is greyed out
        Assert.False(Item(CanvasMenu(w, w.Panel.Cards.First()), "Duplicate").IsEnabled);
        w.Close();
    });

    [Fact]
    public void Layouts_can_be_saved_in_slots_and_loaded_back() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2) { Plain = true }])).Save(FilePath);
        var w = Open();
        MenuItem Slot(MainWindow x, int n) => Item(CanvasMenu(x), "My layouts").Items.OfType<MenuItem>().ElementAt(n);
        string? previousName = null;
        void SaveWithName(int slot, string name, bool cancel = false)
        {
            w.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                var dialog = Application.Current.Windows.OfType<Window>().Single(window => window.Title == "Save layout");
                var content = (StackPanel)dialog.Content;
                var input = content.Children.OfType<TextBox>().Single();
                previousName = input.Text;
                input.Text = name;
                if (cancel) dialog.DialogResult = false;
                else content.Children.OfType<StackPanel>().Single().Children.OfType<Button>()
                    .Single(button => (string)button.Content == "Save").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }));
            Click(Item(Slot(w, slot), "Save current layout here"));
        }
        Assert.Equal("Slot 1 (empty)", (string)Slot(w, 0).Header);
        Assert.False(Item(Slot(w, 0), "Load").IsEnabled);

        // on Large cells, with a movable horizontal line: saved in slot 1 at once
        Click(CellSizeItem(w, "Large"));
        Click(Item(CanvasMenu(w, CellAt(w, 4, 0)), "Add horizontal line"));
        var layout = w.Panel.Grid;
        SaveWithName(0, "  Gaming  ");
        Assert.StartsWith("Slot 1: Gaming — 1 cards, Large, ", (string)Slot(w, 0).Header);
        Assert.Equal("Gaming", PanelSettings.Load(FilePath).LayoutAt(0)!.Name);
        SaveWithName(0, "Changed", cancel: true);
        Assert.Equal("Gaming", previousName);
        Assert.Equal("Gaming", PanelSettings.Load(FilePath).LayoutAt(0)!.Name);
        SaveWithName(0, "Office");
        Assert.Equal("Gaming", previousName);
        Assert.Equal("Office", PanelSettings.Load(FilePath).LayoutAt(0)!.Name);
        w.Close();
        w = Open();
        Assert.StartsWith("Slot 1: Office — 1 cards, Large, ", (string)Slot(w, 0).Header);

        // blank canvas on Medium, then load slot 1: the same cards, separator and cell size
        Click(CellSizeItem(w, "Medium"));
        Click(Item(CanvasMenu(w), "Blank canvas"));
        Assert.Empty(w.Panel.Cards);
        Click(Item(Slot(w, 0), "Load"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        Assert.Equal(layout.Cards, w.Panel.Grid.Cards);
        Assert.Equal(layout.Lines, w.Panel.Grid.Lines);
        Assert.True(CardOf(w, "temp.tctl").Card.Plain);

        // locked: saving still works, loading doesn't
        LockItem(w).IsChecked = true;
        Assert.False(Item(Slot(w, 0), "Load").IsEnabled);
        Assert.True(Item(Slot(w, 1), "Save current layout here").IsEnabled);
        SaveWithName(1, "");
        Assert.NotNull(PanelSettings.Load(FilePath).LayoutAt(1));
        Assert.Null(PanelSettings.Load(FilePath).LayoutAt(1)!.Name);

        // clear
        Click(Item(Slot(w, 0), "Clear"));
        Assert.Equal("Slot 1 (empty)", (string)Slot(w, 0).Header);
        Assert.Null(PanelSettings.Load(FilePath).LayoutAt(0));
        w.Close();
    });

    [Fact]
    public void Layouts_saved_without_a_name_remain_available() => TestUi.Run(() =>
    {
        new PanelSettings().WithLayout(0, new SavedLayout(new CardGrid([]), "medium", DateTime.Now)).Save(FilePath);
        Assert.DoesNotContain("\"name\"", File.ReadAllText(FilePath));
        var w = Open();
        var slot = Item(CanvasMenu(w), "My layouts").Items.OfType<MenuItem>().First();
        Assert.StartsWith("Slot 1: 0 cards, Medium, ", (string)slot.Header);
        Assert.True(Item(slot, "Load").IsEnabled);
        w.Close();
    });

    [Fact]
    public void Readings_placed_in_a_card_or_separator_can_be_cleared() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([
            new("overview.cpu", 0, 0, 8, 4, Inner: [new("temp.tctl", 6, 0, 2, 2)]),
            new(Separators.Horizontal, 0, 4, 18, 1, Inner: [new("sys.clock", 0, 0, 3, 1), new("sys.date", 3, 0, 3, 1)]),
            new("temp.vrm", 8, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        Assert.True(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Clear readings").IsEnabled);
        Click(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Clear readings"));
        Assert.Null(CardOf(w, "overview.cpu").Card.Inner);
        Assert.False(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Clear readings").IsEnabled);   // nothing left

        Click(Item(CanvasMenu(w, w.Panel.SeparatorViews.Single()), "Clear readings"));
        Assert.Empty(w.Panel.SeparatorViews);
        Assert.Single(w.Panel.Grid.Lines!);

        // a single-reading card has no readings to clear: no item
        Assert.DoesNotContain("Clear readings", Headers(CanvasMenu(w, CardOf(w, "temp.vrm"))));
        w.Close();
    });

    [Fact]
    public void Canvas_edits_can_be_undone_and_redone() => TestUi.Run(() =>
    {
        var w = Open();
        Assert.False(Item(CanvasMenu(w), "Undo").IsEnabled);
        Click(Item(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Temperatures"), "CPU Tctl"));
        Click(Item(CanvasMenu(w, CardOf(w, "temp.tctl")), "Plain (no background)"));
        Click(CellSizeItem(w, "Large"));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);

        // a move that doesn't fit isn't an edit: nothing to undo for it
        w.Panel.BeginDrag(CardOf(w, "temp.tctl"));
        w.Panel.PreviewAt(13, 3);
        w.Panel.DropCard();

        Assert.True(w.Undo());                                   // the cell size
        Assert.Equal(CellSize.Medium, w.Panel.Geometry.Grid.Size);
        Assert.True(w.Undo());                                   // plain
        Assert.False(CardOf(w, "temp.tctl").Card.Plain);
        Assert.True(Item(CanvasMenu(w), "Redo").IsEnabled);
        Assert.True(w.Redo());
        Assert.True(CardOf(w, "temp.tctl").Card.Plain);
        Click(Item(CanvasMenu(w), "Undo"));
        Assert.True(w.Undo());                                   // the card itself
        Assert.Empty(w.Panel.Cards);
        Assert.False(w.Undo());                                  // nothing left
        Assert.False(Item(CanvasMenu(w), "Undo").IsEnabled);

        // a new edit drops what could be redone; locked, neither works
        Click(Item(CanvasMenu(w), "Default layout"));
        Assert.False(Item(CanvasMenu(w), "Redo").IsEnabled);
        LockItem(w).IsChecked = true;
        Assert.False(Item(CanvasMenu(w), "Undo").IsEnabled);
        Assert.False(w.Undo());
        w.Close();
    });

    [Fact]
    public void The_selected_card_moves_with_the_arrow_keys() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2), new("temp.vrm", 4, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        int Tctl() => w.Panel.Cards.Single(c => c.Card.Content == "temp.tctl").Index;
        Assert.True(w.CardKey(Tctl(), System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.None));
        Assert.True(w.CardKey(Tctl(), System.Windows.Input.Key.Down, System.Windows.Input.ModifierKeys.None));
        Assert.Equal((1, 1), (CardOf(w, "temp.tctl").Card.Col, CardOf(w, "temp.tctl").Card.Row));
        // left edge and neighbours: a move that doesn't fit leaves it in place
        w.CardKey(Tctl(), System.Windows.Input.Key.Left, System.Windows.Input.ModifierKeys.None);
        w.CardKey(Tctl(), System.Windows.Input.Key.Left, System.Windows.Input.ModifierKeys.None);
        Assert.Equal(0, CardOf(w, "temp.tctl").Card.Col);
        w.CardKey(Tctl(), System.Windows.Input.Key.Up, System.Windows.Input.ModifierKeys.None);
        w.CardKey(Tctl(), System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.None);
        w.CardKey(Tctl(), System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.None);
        w.CardKey(Tctl(), System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.None);   // would overlap temp.vrm at column 5
        Assert.Equal((2, 0), (CardOf(w, "temp.tctl").Card.Col, CardOf(w, "temp.tctl").Card.Row));
        // Ctrl+D duplicates, Delete removes, Undo puts it back
        Assert.True(w.CardKey(Tctl(), System.Windows.Input.Key.D, System.Windows.Input.ModifierKeys.Control));
        Assert.Equal(2, w.Panel.Cards.Count(c => c.Card.Content == "temp.tctl"));
        Assert.True(w.CardKey(w.Panel.Cards.First(c => c.Card.Content == "temp.vrm").Index, System.Windows.Input.Key.Delete, System.Windows.Input.ModifierKeys.None));
        Assert.DoesNotContain(w.Panel.Cards, c => c.Card.Content == "temp.vrm");
        Assert.True(w.Undo());
        Assert.Contains(w.Panel.Cards, c => c.Card.Content == "temp.vrm");
        Assert.False(w.CardKey(0, System.Windows.Input.Key.A, System.Windows.Input.ModifierKeys.None));
        // locked: keys do nothing
        LockItem(w).IsChecked = true;
        Assert.False(w.CardKey(0, System.Windows.Input.Key.Right, System.Windows.Input.ModifierKeys.None));
        w.Close();
    });

    [Fact]
    public void The_panel_can_be_dimmed() => TestUi.Run(() =>
    {
        var w = Open();
        Assert.Equal(1, w.Panel.Opacity);
        var levels = Item(CanvasMenu(w), "Brightness");
        Assert.True(levels.IsEnabled);
        Assert.Equal(["100%", "75%", "50%", "25%"], Headers(levels));
        Assert.True(Item(levels, "100%").IsChecked);
        Click(Item(Item(CanvasMenu(w), "Brightness"), "50%"));
        Assert.Equal(0.5, w.Panel.Opacity);
        Assert.Equal(System.Windows.Media.Brushes.Black, w.Background);
        Assert.Equal(50, PanelSettings.Load(FilePath).Brightness);   // saved at once
        Assert.True(Item(Item(CanvasMenu(w), "Brightness"), "50%").IsChecked);

        // kept after a restart, and works while locked
        LockItem(w).IsChecked = true;
        var after = Open();
        Assert.Equal(0.5, after.Panel.Opacity);
        Assert.True(Item(CanvasMenu(after), "Brightness").IsEnabled);
        Click(Item(Item(CanvasMenu(after), "Brightness"), "100%"));
        Assert.Equal(1, after.Panel.Opacity);
        Assert.NotEqual(System.Windows.Media.Brushes.Black, after.Background);

        // an unknown saved value counts as 100 %
        Assert.Equal(1, new PanelSettings(Brightness: 33).BrightnessFraction);
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void A_layout_can_be_exported_to_a_file_and_imported_back() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.tctl", 0, 0, 2, 2) { Plain = true },
            new(Separators.Horizontal, 0, 4, 18, 1, Inner: [new("sys.clock", 0, 0, 3, 1)])])).Save(FilePath);
        var w = Open();
        Click(CellSizeItem(w, "Large"));
        var layout = w.Panel.Grid.Cards.ToList();
        static string Json(IEnumerable<GridCard> cards) => System.Text.Json.JsonSerializer.Serialize(cards);
        string file = Path.Combine(_dir, "exported.json");
        Assert.True(w.ExportLayout(file));
        Assert.Contains("\"cellSize\": \"large\"", File.ReadAllText(file));
        var menu = Item(CanvasMenu(w), "My layouts");
        Assert.Contains("Export current layout to file…", Headers(menu));
        Assert.True(Item(menu, "Import layout from file…").IsEnabled);

        // another panel imports it: same cards, separator, readings and cell size
        Click(Item(CanvasMenu(w), "Blank canvas"));
        Click(CellSizeItem(w, "Medium"));
        Assert.True(w.ImportLayout(file));
        Assert.Equal(CellSize.Large, w.Panel.Geometry.Grid.Size);
        Assert.Equal(Json(layout), Json(w.Panel.Grid.Cards));   // readings compared by content

        // a file that isn't a layout: nothing changes
        string bad = Path.Combine(_dir, "bad.json");
        File.WriteAllText(bad, "{ not json");
        Assert.False(w.ImportLayout(bad));
        Assert.False(w.ImportLayout(Path.Combine(_dir, "missing.json")));
        Assert.Equal(Json(layout), Json(w.Panel.Grid.Cards));   // readings compared by content

        // locked: importing is refused
        LockItem(w).IsChecked = true;
        Assert.False(Item(Item(CanvasMenu(w), "My layouts"), "Import layout from file…").IsEnabled);
        Assert.False(w.ImportLayout(file));
        w.Close();
    });

    [Fact]
    public void Lines_are_added_moved_resized_and_removed() => TestUi.Run(() =>
    {
        var w = Open();
        Assert.Contains("Add horizontal line", Headers(CanvasMenu(w, CellAt(w, 3, 1))));
        Click(Item(CanvasMenu(w, CellAt(w, 3, 1)), "Add horizontal line"));
        Assert.Equal([new GridLine(true, 2, 0, 18)], w.Panel.Grid.Lines);
        Assert.Single(w.Panel.LineViews);
        Assert.Equal(90, w.Panel.FreeCells.Count());                // no cell taken
        var r = w.Panel.LineRect(w.Panel.Grid.Lines![0]);
        var g = w.Panel.Geometry.Grid;
        Assert.True(r.Top > g.Rect(0, 1, 1, 1).Bottom && r.Bottom < g.Rect(0, 2, 1, 1).Top, $"{r} is in the gap");

        // drag it down one row, then its right end in to column 10, then its left end to column 3
        var mid = new Point(r.X + r.Width / 2, r.Y);
        w.Panel.BeginLineDrag(0, PanelView.LineDrag.Move, mid);
        w.Panel.LineDragTo(new Point(mid.X, g.Rect(0, 3, 1, 1).Top - 3));
        w.Panel.DropLine();
        Assert.Equal(new GridLine(true, 3, 0, 18), w.Panel.Grid.Lines![0]);
        w.Panel.BeginLineDrag(0, PanelView.LineDrag.End, new Point(r.Right, r.Y));
        w.Panel.LineDragTo(new Point(g.Rect(9, 0, 1, 1).Right + 2, r.Y));
        w.Panel.DropLine();
        w.Panel.BeginLineDrag(0, PanelView.LineDrag.Start, new Point(r.X, r.Y));
        w.Panel.LineDragTo(new Point(g.Rect(2, 0, 1, 1).Left + 2, r.Y));
        w.Panel.DropLine();
        Assert.Equal(new GridLine(true, 3, 2, 8), w.Panel.Grid.Lines![0]);

        // its menu: Full length, Remove; undo works; saved on lock
        var grip = w.Panel.LineGrips.First();
        Assert.Equal(["Horizontal line", "Extend to next line or edge", "Full length", "Remove"], Headers(CanvasMenu(w, grip)).Take(4));
        Click(Item(CanvasMenu(w, grip), "Full length"));
        Assert.Equal(new GridLine(true, 3, 0, 18), w.Panel.Grid.Lines![0]);
        Click(Item(CanvasMenu(w, CellAt(w, 5, 0)), "Add vertical line"));
        LockItem(w).IsChecked = true;
        Assert.Empty(w.Panel.LineGrips);                              // locked: drawn only
        var after = Open();
        Assert.Equal([new GridLine(true, 3, 0, 18), new GridLine(false, 6, 0, 5)], after.Panel.Grid.Lines);
        LockItem(after).IsChecked = false;
        Click(Item(CanvasMenu(after, after.Panel.LineGrips.First()), "Remove"));
        Assert.Equal([new GridLine(false, 6, 0, 5)], after.Panel.Grid.Lines);
        Assert.True(after.Undo());
        Assert.Equal(2, after.Panel.Grid.Lines!.Count);
        foreach (var x in new[] { w, after }) x.Close();
    });

    static string AllText(DependencyObject root)
    {
        var all = new List<string>();
        void Walk(DependencyObject d)
        {
            if (d is TextBlock tb) all.Add(tb.Inlines.Count > 0 ? string.Concat(tb.Inlines.OfType<System.Windows.Documents.Run>().Select(r => r.Text)) : tb.Text);
            if (d is RingGauge g) all.Add(g.UnitLabel);
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++) Walk(System.Windows.Media.VisualTreeHelper.GetChild(d, i));
        }
        Walk(root);
        return string.Join(" | ", all);
    }

    [Fact]
    public void Every_label_of_a_card_can_be_renamed() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 6, 4), new("temp.tctl", 6, 0, 2, 2), new("overview.gpu1", 8, 0, 6, 4)])).Save(FilePath);
        var w = Open();
        int Index(string id) => w.Panel.Grid.Cards.ToList().FindIndex(c => c.Content == id);
        var cpuLabels = w.LabelsOf(Index("overview.cpu"));
        foreach (var l in new[] { "CPU · Ryzen 9 9950X3D", "CPU TEMP", "POWER", "RAM MB", "LOAD" }) Assert.Contains(l, cpuLabels);
        Assert.True(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Rename labels…").IsEnabled);

        // rename a stat label, the gauge label and the title
        EditGridFor(w, g => g.SetLabels(Index("overview.cpu"), new Dictionary<string, string> { ["CPU TEMP"] = "Package", ["LOAD"] = "BUSY", ["CPU · Ryzen 9 9950X3D"] = "Workstation", ["POWER"] = "POWER", ["RAM MB"] = " " }));
        Refresh(w);
        var cpu = CardOf(w, "overview.cpu");
        Assert.Equal(new Dictionary<string, string> { ["CPU TEMP"] = "Package", ["LOAD"] = "BUSY", ["CPU · Ryzen 9 9950X3D"] = "Workstation" }, cpu.Card.Labels);   // unchanged and empty ones dropped
        string text = AllText(cpu);
        Assert.Contains("PACKAGE", text);                                                   // stat labels are shown in capitals
        Assert.Contains("BUSY", text);
        Assert.Contains("Workstation", text);
        Assert.DoesNotContain("CPU TEMP", text);
        Assert.Contains("RAM MB", text);
        Assert.DoesNotContain("PACKAGE", AllText(CardOf(w, "temp.tctl")));                 // other cards keep theirs

        // a reading's name, and a GPU card's full name (renamed under its short label)
        var tctlName = w.LabelsOf(Index("temp.tctl")).Single();
        EditGridFor(w, g => g.SetLabels(Index("temp.tctl"), new Dictionary<string, string> { [tctlName] = "Die" }));
        Assert.Contains("GPU 1", w.LabelsOf(Index("overview.gpu1")));
        EditGridFor(w, g => g.SetLabels(Index("overview.gpu1"), new Dictionary<string, string> { ["GPU 1"] = "Render GPU" }));
        Refresh(w);
        Assert.Contains("Die", AllText(CardOf(w, "temp.tctl")));
        Assert.Contains("Render GPU", AllText(CardOf(w, "overview.gpu1")));

        // saved on lock
        LockItem(w).IsChecked = true;
        var after = Open();
        Assert.Equal("Package", CardOf(after, "overview.cpu").Card.Labels!["CPU TEMP"]);
        Assert.Contains("Die", AllText(CardOf(after, "temp.tctl")));
        foreach (var x in new[] { w, after }) x.Close();
    });

    [Fact]
    public void A_text_card_shows_the_users_text() => TestUi.Run(() =>
    {
        var w = Open();
        Click(Item(Item(CanvasMenu(w, CellAt(w, 0, 0)), "Overviews"), "Text"));
        var card = CardOf(w, CardCatalog.TextCardId);
        Assert.Equal((4, 1), (card.Card.W, card.Card.H));
        Assert.Contains("Text", AllText(card));                                            // empty: a muted hint
        Assert.Contains("Edit text…", Headers(CanvasMenu(w, card)));
        EditGridFor(w, g => g.SetText(0, "  Gaming rig\nRoom 2 "));
        Refresh(w);
        card = CardOf(w, CardCatalog.TextCardId);
        Assert.Equal("Gaming rig\nRoom 2", card.Card.Text);
        Assert.Contains("Gaming rig\nRoom 2", AllText(card));
        LockItem(w).IsChecked = true;
        Assert.Contains("\"text\": \"Gaming rig\\nRoom 2\"", File.ReadAllText(FilePath));
        var after = Open();
        Assert.Equal("Gaming rig\nRoom 2", CardOf(after, CardCatalog.TextCardId).Card.Text);
        foreach (var x in new[] { w, after }) x.Close();
    });

    static List<RingGauge> Gauges(DependencyObject root)
    {
        var all = new List<RingGauge>();
        void Walk(DependencyObject d)
        {
            if (d is RingGauge g) all.Add(g);
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(d); i++) Walk(System.Windows.Media.VisualTreeHelper.GetChild(d, i));
        }
        Walk(root);
        return all;
    }

    [Fact]
    public void A_cards_gauges_can_be_rings_or_bars() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 6, 4), new("cpu.load", 6, 0, 4, 3), new("temp.tctl", 10, 0, 2, 2),
            new("overview.gpu1", 12, 0, 6, 4)])).Save(FilePath);
        var w = Open();
        Assert.All(Gauges(CardOf(w, "overview.cpu")), g => Assert.Equal(GaugeShape.Ring, g.Shape));   // rings by default
        Assert.NotEmpty(Gauges(CardOf(w, "cpu.load")));
        Assert.Contains("Gauge style", Headers(CanvasMenu(w, CardOf(w, "cpu.load"))));
        Assert.DoesNotContain("Gauge style", Headers(CanvasMenu(w, CardOf(w, "temp.tctl"))));   // no gauge: no choice
        Assert.DoesNotContain("Gauge style", Headers(CanvasMenu(w, CardOf(w, "overview.cpu"))));   // its gauge has its own menu
        var style = Item(CanvasMenu(w, Gauges(CardOf(w, "overview.cpu")).Single()), "Gauge style");   // Ring / Bar in the gauge's Gauge style submenu
        Assert.True(Item(style, "Ring").IsChecked);

        Click(Item(style, "Bar"));
        Refresh(w);
        Assert.Equal(GaugeShape.Bar, CardOf(w, "overview.cpu").Card.Gauge);
        Assert.All(Gauges(CardOf(w, "overview.cpu")), g => Assert.Equal(GaugeShape.Bar, g.Shape));
        Assert.All(Gauges(CardOf(w, "cpu.load")), g => Assert.Equal(GaugeShape.Ring, g.Shape));          // other cards keep theirs
        Assert.True(Item(CanvasMenu(w, Gauges(CardOf(w, "overview.cpu")).Single()), "Bar").IsChecked);

        Click(Item(Item(CanvasMenu(w, CardOf(w, "cpu.load")), "Gauge style"), "Bars on every card"));
        Refresh(w);
        foreach (var id in new[] { "overview.cpu", "cpu.load", "overview.gpu1" })
            Assert.All(Gauges(CardOf(w, id)), g => Assert.Equal(GaugeShape.Bar, g.Shape));
        Click(Item(CanvasMenu(w, Gauges(CardOf(w, "overview.gpu1")).Single()), "Ring"));
        Refresh(w);
        Assert.Equal(GaugeShape.Ring, CardOf(w, "overview.gpu1").Card.Gauge);

        LockItem(w).IsChecked = true;
        Assert.Contains("\"gauge\": \"Bar\"", File.ReadAllText(FilePath));
        var after = Open();
        Assert.All(Gauges(CardOf(after, "cpu.load")), g => Assert.Equal(GaugeShape.Bar, g.Shape));
        Assert.All(Gauges(CardOf(after, "overview.gpu1")), g => Assert.Equal(GaugeShape.Ring, g.Shape));
        foreach (var x in new[] { w, after }) x.Close();
    });
    [Fact]
    public void Emptying_every_head_stat_turns_their_columns_into_free_cells() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 8, 5)])).Save(FilePath);
        var w = Open();
        var head = CardOf(w, "overview.cpu").Card.HeadSize!.Value;
        Assert.False(CardOf(w, "overview.cpu").Card.InnerFree(head.W - 1, 0));                      // the stats' column: head
        EditGridFor(w, g => g.SetHead(0, 0, HeadStats.Cleared).SetHead(0, 1, HeadStats.Cleared));
        Assert.False(w.Panel.Grid.Cards[0].GaugeOnly);                                               // one stat left: the head stays
        EditGridFor(w, g => g.SetHead(0, 2, HeadStats.Cleared));
        var card = w.Panel.Grid.Cards[0];
        Assert.True(card.GaugeOnly);
        Assert.Equal((head.H, head.H), card.HeadSize);                                               // only the gauge: as wide as tall
        Assert.True(card.InnerFree(head.H, 0));                                                      // its old column: free cells
        Refresh(w);
        var view = CardOf(w, "overview.cpu");
        Assert.Contains(view.InnerCells, c => Math.Abs(c.X - w.Panel.Geometry.Grid.CellInCard(head.H, 0).X) < 0.5);   // aligned with the canvas cells
        Assert.Single(Gauges(view));
        Assert.Contains("Show head stats again", Headers(CanvasMenu(w, view)));
        Assert.Contains("Show head stats again", Headers(CanvasMenu(w, Gauges(view).Single())));

        // a reading placed there, then the stats back: the reading in their way goes
        EditGridFor(w, g => g.AddInner(0, "temp.tctl", head.H, 0));
        Assert.Single(w.Panel.Grid.Cards[0].Inner!);
        Click(Item(CanvasMenu(w, CardOf(w, "overview.cpu")), "Show head stats again"));
        Assert.False(w.Panel.Grid.Cards[0].GaugeOnly);
        Assert.Null(w.Panel.Grid.Cards[0].Inner);
        w.Close();
    });
    [Fact]
    public void Memory_and_other_bar_readings_can_be_rings_or_bars() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("ram.used", 0, 0, 3, 3), new("gpu1.vram", 3, 0, 3, 3), new("temp.tctl", 6, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        Assert.Empty(Gauges(CardOf(w, "ram.used")));                                                 // a tile with a bar by default
        var style = Item(CanvasMenu(w, CardOf(w, "ram.used")), "Gauge style");
        Assert.True(Item(style, "Bar").IsChecked);
        Assert.DoesNotContain("Gauge style", Headers(CanvasMenu(w, CardOf(w, "temp.tctl"))));      // no range: no gauge

        Click(Item(style, "Ring"));
        Refresh(w);
        var ring = Gauges(CardOf(w, "ram.used")).Single();
        Assert.Equal((GaugeShape.Ring, "GB", 1024.0), (ring.Shape, ring.UnitLabel, ring.Divisor));  // memory in GB in the ring
        Assert.Empty(Gauges(CardOf(w, "gpu1.vram")));                                                // other cards keep theirs
        Assert.True(Item(Item(CanvasMenu(w, CardOf(w, "ram.used")), "Gauge style"), "Ring").IsChecked);

        Click(Item(Item(CanvasMenu(w, CardOf(w, "ram.used")), "Gauge style"), "Bar"));
        Refresh(w);
        Assert.Empty(Gauges(CardOf(w, "ram.used")));                                                 // back to the tile and its bar
        w.Close();
    });

    [Fact]
    public void Temperatures_fit_2x2_and_3x1_on_extra_small_cells()
    {
        var xs = CellSize.ExtraSmall;
        foreach (var id in CardCatalog.All.Where(c => c.Reading?.Group == "Temperatures").Select(c => c.Id))   // every one, long names too
        {
            Assert.True(CardGrid.SizeFits(id, 2, 2, xs), $"{id} 2×2");
            Assert.True(CardGrid.SizeFits(id, 3, 1, xs), $"{id} 3×1");
            Assert.False(CardGrid.SizeFits(id, 2, 1, xs), $"{id} 2×1 is too small");
            Assert.Equal("strip", CardCatalog.Find(id)!.VariantFor(3, 1, xs).Name);
            Assert.Equal("mini", CardCatalog.Find(id)!.VariantFor(2, 2, xs).Name);
        }
        // every other reading, the CPU and GPU overviews and the text card come as small too
        foreach (var c in CardCatalog.All.Where(c => c.Kind is CardKind.Reading or CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 or CardKind.Text))
        {
            Assert.True(CardGrid.SizeFits(c.Id, 2, 2, xs), $"{c.Id} 2×2");
            Assert.True(CardGrid.SizeFits(c.Id, 3, 1, xs), $"{c.Id} 3×1");
            Assert.False(CardGrid.SizeFits(c.Id, 2, 1, xs), $"{c.Id} 2×1 is too small");
        }
        Assert.Equal("mini", CardCatalog.Find("overview.cpu")!.VariantFor(2, 2, xs).Name);
        Assert.Equal("line", CardCatalog.Find("fan.cpu")!.VariantFor(2, 1, CellSize.Medium).Name);   // other cell sizes keep their cards

        // a 3×1 card is valid on the grid and survives a conversion to another cell size and back
        var grid = new CardGrid([new("temp.tctl", 0, 0, 3, 1), new("temp.vrm", 3, 0, 2, 2)], 30, 9, xs);
        Assert.Equal(2, grid.Normalise(CardCatalog.IsKnown).Cards.Count);
        var medium = grid.ConvertTo(CanvasGeometry.For(xs).Grid, CanvasGeometry.For(CellSize.Medium).Grid);
        Assert.Equal(2, medium.Cards.Count);
        Assert.All(medium.Cards, c => Assert.True(CardGrid.SizeFits(c.Content, c.W, c.H, CellSize.Medium)));
    }

    [Fact]
    public void Sensor_cards_can_show_their_maximum() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("temp.cpu", 0, 0, 2, 2), new("temp.vrm", 2, 0, 2, 2), new("fan.aio", 4, 0, 2, 2),
            new("overview.storage", 6, 0, 8, 4), new("ram.used", 14, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        StatTile Tile(string id) => CardOf(w, id).Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<StatTile>().First();
        Assert.Null(Tile("temp.cpu").Def!.ShownMax);                                            // the value only by default

        // a rated maximum (Ryzen 9 9950X3D Tjmax 95 °C): shown at once
        var show = Item(CanvasMenu(w, CardOf(w, "temp.cpu")), "Show maximum (/ 95 °C)");
        Click(show);
        Refresh(w);
        Assert.Equal(95, Tile("temp.cpu").Def!.ShownMax);
        Assert.Equal(" / 95°C", ReadingMaxes.Unit(Tile("temp.cpu").Def!, "°C"));
        Assert.True(Item(CanvasMenu(w, CardOf(w, "temp.cpu")), "Show maximum (/ 95 °C)").IsChecked);

        // its own maximum replaces the rated one
        w.AskMaxForTest = (_, _) => (true, 90);
        Click(Item(CanvasMenu(w, CardOf(w, "temp.cpu")), "Set maximum…"));
        Refresh(w);
        Assert.Equal(90, Tile("temp.cpu").Def!.ShownMax);

        // no rated maximum (VRM): asked first; cancelling leaves it off
        w.AskMaxForTest = (_, _) => (false, null);
        Click(Item(CanvasMenu(w, CardOf(w, "temp.vrm")), "Show maximum…"));
        Refresh(w);
        Assert.False(CardOf(w, "temp.vrm").Card.ShowMax);
        w.AskMaxForTest = (_, _) => (true, 110);
        Click(Item(CanvasMenu(w, CardOf(w, "temp.vrm")), "Show maximum…"));
        Refresh(w);
        Assert.Equal((true, 110.0), (CardOf(w, "temp.vrm").Card.ShowMax, CardOf(w, "temp.vrm").Card.Max!.Value));
        Assert.Equal(110, Tile("temp.vrm").Def!.ShownMax);

        // a fan: its range; a group card: every reading with a maximum, no Set maximum; memory: its total instead
        Assert.Contains("Show maximum (/ 4000 rpm)", Headers(CanvasMenu(w, CardOf(w, "fan.aio"))));
        var storage = Headers(CanvasMenu(w, CardOf(w, "overview.storage")));
        Assert.Contains("Show maximum (62 / 95°C)", storage);
        Assert.DoesNotContain("Set maximum…", storage);
        Assert.DoesNotContain(Headers(CanvasMenu(w, CardOf(w, "ram.used"))), h => h.StartsWith("Show maximum"));

        LockItem(w).IsChecked = true;   // saved with the card
        var saved = PanelSettings.Load(FilePath).Grid!.Cards;
        Assert.Equal((true, 90.0), (saved[0].ShowMax, saved[0].Max!.Value));
        w.Close();
    });

    [Fact]
    public void A_card_filled_with_stats_shows_its_maximum_from_a_stats_menu() => TestUi.Run(() =>
    {
        // the user's "Local AI completed" layout: fans and RAM in the Drives card's stat slots, which cover the whole card
        string[] head = ["drive1.used", "drive1.free", "drive1.temp", "drive1.read", "drive1.write", "ram.used", "drive2.used", "drive2.free",
            "drive2.temp", "drive2.read", "drive2.write", "fan.aio", "fan.cpu", "temp.tctl", "temp.vrm", "net.down", "net.up", "sys.uptime",
            "sys.clock", "gpu1.fan", "gpu2.fan"];
        new PanelSettings(Grid: new CardGrid([new("overview.drives", 0, 1, 3, 7) { Head = [.. head] }], 30, 9, CellSize.ExtraSmall),
            CellSize: CellSize.ExtraSmall.Key()).Save(FilePath);
        var w = Open();
        var slot = CardVisuals.HeadSlots(CardOf(w, "overview.drives")).ElementAt(12);   // fan.cpu
        var show = Item(CanvasMenu(w, slot), "Show maximum on this card (62 / 95°C)");
        Assert.False(show.IsChecked);
        Assert.Contains("Show total memory on this card (11.6 / 64 GB)", Headers(CanvasMenu(w, slot)));
        Click(show);
        Refresh(w);
        Assert.True(CardOf(w, "overview.drives").Card.ShowMax);
        var defs = Descendants(CardOf(w, "overview.drives")).Select(d => d is StatTile t ? t.Def : d is BarItem b ? b.Def : null).OfType<SensorDef>().ToList();
        Assert.Equal(2500, defs.Single(d => d.Id == "fan.cpu").ShownMax);
        // and drawn: "/2500" in the fan's slot
        var fan = Descendants(CardOf(w, "overview.drives")).OfType<FrameworkElement>().First(e => (e as StatTile)?.Def?.Id == "fan.cpu" || (e as BarItem)?.Def?.Id == "fan.cpu");
        string drawn = string.Concat(Descendants(fan).OfType<TextBlock>().Where(t => t.Visibility == Visibility.Visible)
            .Select(t => t.Text + string.Concat(t.Inlines.OfType<Run>().Select(r => r.Text))));
        Assert.True(drawn.Replace(" ", "").Contains("/2500"), drawn);
        Assert.True(Item(CanvasMenu(w, CardVisuals.HeadSlots(CardOf(w, "overview.drives")).ElementAt(12)), "Show maximum on this card (62 / 95°C)").IsChecked);
        w.Close();
    });

    [Fact]
    public void A_fans_maximum_shows_on_a_small_ring_card() => TestUi.Run(() =>
    {
        // the user's layout: fans on 4×2 Extra small cards; with a gauge style the maximum sits at its end, else after the value ("/2500")
        var g = CanvasGeometry.For(CellSize.ExtraSmall).Grid;
        foreach (var (id, max) in new[] { ("fan.cpu", "2500"), ("gpu1.fan", "3500"), ("gpu2.fan", "3500") })
            foreach (var gauge in new GaugeShape?[] { GaugeShape.Ring, GaugeShape.Bar, null })
            {
                var card = new GridCard(id, 0, 0, 4, 2) { ShowMax = true, Gauge = gauge };
                var view = new CardView(card, 0, g) { DataContext = new PcStatDisplay.ViewModels.MainViewModel() };
                view.Measure(new Size(view.Width, view.Height));
                view.Arrange(new Rect(0, 0, view.Width, view.Height));
                view.UpdateLayout();
                string text = string.Concat(Descendants(view).OfType<TextBlock>().Where(t => t.Visibility == Visibility.Visible)
                    .Select(t => t.Text + string.Concat(t.Inlines.OfType<Run>().Select(r => r.Text))));
                if (gauge == GaugeShape.Ring)   // at the ring's end, the value with no "/ 2500"
                {
                    var ring = Descendants(view).OfType<RingGauge>().First();
                    Assert.Equal((max, double.Parse(max)), (ring.MaxLabel, ring.Maximum));
                    Assert.DoesNotContain("/", text);
                }
                else if (gauge == GaugeShape.Bar)   // at the bar's right end: "3500", and the bar ends there
                {
                    Assert.DoesNotContain("/", text);
                    Assert.Contains(max, text);
                    Assert.Equal(double.Parse(max), Descendants(view).OfType<MeterBar>().First(b => b.Visibility == Visibility.Visible).Maximum);
                }
                else Assert.True(text.Replace(" ", "").Contains("/" + max), $"{id}: {text}");   // no gauge: after the value
            }
    });

    [Fact]
    public void A_temperature_name_too_long_for_a_small_card_is_hidden() => TestUi.Run(() =>
    {
        // "MP700 PRO" doesn't fit 3×1 or 2×2 Extra small cells: the temperature alone, the name in the tooltip; "Tctl" fits
        var g = CanvasGeometry.For(CellSize.ExtraSmall).Grid;
        IEnumerable<DependencyObject> Parts(string id, int w, int h)
        {
            var view = new CardView(new GridCard(id, 0, 0, w, h), 0, g) { DataContext = new PcStatDisplay.ViewModels.MainViewModel() };
            view.Measure(new Size(view.Width, view.Height));
            view.Arrange(new Rect(0, 0, view.Width, view.Height));
            view.UpdateLayout();
            return Descendants(view);
        }
        var strip = Parts("drive2.temp", 3, 1).OfType<BarItem>().Single();
        Assert.Equal("MP700 PRO", strip.ToolTip);
        Assert.DoesNotContain("MP700", string.Concat(Descendants(strip).OfType<TextBlock>().Select(t => t.Text)));
        var mini = Parts("drive2.temp", 2, 2).OfType<StatTile>().Single();
        Assert.Equal("MP700 PRO", mini.ToolTip);
        Assert.All(Descendants(mini).OfType<TextBlock>().Where(t => t.Text == "MP700 PRO"), t => Assert.Equal(Visibility.Collapsed, t.Visibility));

        Assert.Null(Parts("temp.tctl", 3, 1).OfType<BarItem>().Single().ToolTip);   // the name fits: shown
        Assert.Null(Parts("temp.tctl", 2, 2).OfType<StatTile>().Single().ToolTip);
    });

    [Fact]
    public void Pressing_a_stats_number_does_not_crash() => TestUi.Run(() =>
    {
        // a stat's number is a Run (not a Visual): pressing it once threw "'Run' is not a Visual or Visual3D"
        new PanelSettings(Grid: new CardGrid([new("overview.cpu", 0, 0, 6, 4)])).Save(FilePath);
        var w = Open();
        LockItem(w).IsChecked = false;
        Refresh(w);
        var run = CardOf(w, "overview.cpu").Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<TextBlock>()
            .SelectMany(t => t.Inlines).OfType<System.Windows.Documents.Run>().First();
        var down = new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left) { RoutedEvent = System.Windows.Input.Mouse.MouseDownEvent };
        run.RaiseEvent(down);
        Assert.True(down.Handled);   // reached the card (it starts a drag), no exception
        w.Close();
    });

    [Fact]
    public void Memory_cards_can_show_the_total() => TestUi.Run(() =>
    {
        new PanelSettings(Grid: new CardGrid([new("ram.used", 0, 0, 3, 3), new("overview.gpu1", 3, 0, 6, 4), new("temp.tctl", 9, 0, 2, 2)])).Save(FilePath);
        var w = Open();
        StatTile Ram() => CardOf(w, "ram.used").Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<StatTile>().Single();
        Assert.Equal(" MB", Ram().Def!.Unit);                                                             // used only by default
        Assert.DoesNotContain("Show total memory (11.6 / 64 GB)", Headers(CanvasMenu(w, CardOf(w, "temp.tctl"))));   // no memory: no item
        Assert.Contains("Show total memory (11.6 / 64 GB)", Headers(CanvasMenu(w, CardOf(w, "overview.gpu1"))));      // its VRAM head stat

        var total = Item(CanvasMenu(w, CardOf(w, "ram.used")), "Show total memory (11.6 / 64 GB)");
        Assert.False(total.IsChecked);
        Click(total);
        Refresh(w);
        Assert.Equal((" / 64 GB", 1), (Ram().Def!.Unit, Ram().Def!.Decimals));                             // "11.6 / 64 GB"
        Assert.True(Item(CanvasMenu(w, CardOf(w, "ram.used")), "Show total memory (11.6 / 64 GB)").IsChecked);

        Click(Item(Item(CanvasMenu(w, CardOf(w, "ram.used")), "Gauge style"), "Ring"));                     // in the ring: "/64 GB"
        Refresh(w);
        Assert.Equal("/64 GB", Gauges(CardOf(w, "ram.used")).Single().UnitLabel);

        Click(Item(CanvasMenu(w, CardOf(w, "overview.gpu1")), "Show total memory (11.6 / 64 GB)"));
        Refresh(w);
        Assert.Contains(CardOf(w, "overview.gpu1").Children.OfType<FrameworkElement>().SelectMany(Descendants).OfType<TextBlock>(), t => t.Text == "VRAM GB");
        w.Close();
    });

    /// <summary>Applies an edit to the window's canvas the way its menus do (through the same undoable path).</summary>
    static void EditGridFor(MainWindow w, Func<CardGrid, CardGrid> edit) => w.EditFromTest(edit);

    // --- custom overviews: the zone tool, My overviews, zone overview cards ---

    /// <summary>A GPU 1 load card (2×2) at column 4, row 1 and a GPU 1 fan card (2×1) beside it, on the blank canvas.</summary>
    static MainWindow WithCoolingCards(MainWindow w)
    {
        w.EditFromTest(g => g with { Cards = [new("gpu1.load", 4, 1, 2, 2), new("gpu1.fan", 6, 1, 2, 1)] });
        Refresh(w);
        return w;
    }

    sealed class TestSource : PresentationSource
    {
        protected override CompositionTarget GetCompositionTargetCore() => null!;
        public override Visual RootVisual { get; set; } = null!;
        public override bool IsDisposed => false;
    }

    static void PressEscape(UIElement on) =>
        on.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, new TestSource(), 0, System.Windows.Input.Key.Escape)
        { RoutedEvent = System.Windows.Input.Keyboard.KeyDownEvent });

    [Fact]
    public void The_zone_tool_reports_the_traced_cells_snapped_and_clamped() => TestUi.Run(() =>
    {
        var w = Open();
        (int, int, int, int)? reported = null;
        w.Panel.BeginZoneMode(c => reported = c);
        Assert.True(w.Panel.InZoneMode);
        w.Panel.ZoneDragFrom(7, 3);
        w.Panel.ZoneDragTo(2, 1);                         // dragged up and left: the rectangle is the same
        Assert.Equal((2, 1, 6, 3), w.Panel.ZoneCells);
        w.Panel.ZoneDragTo(2, 99);                        // past the bottom edge: clamped to the last row
        Assert.Equal((2, 3, 6, w.Panel.Grid.Rows - 3), w.Panel.ZoneCells);
        w.Panel.ZoneDragTo(2, 1);
        w.Panel.DropZone();
        Assert.Equal((2, 1, 6, 3), reported);
        Assert.False(w.Panel.InZoneMode);
    });

    [Fact]
    public void Escape_or_locking_cancels_the_zone_tool_and_changes_nothing() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        var before = JsonSerializer.Serialize(w.Panel.Grid);
        w.NamePrompt = (_, _, _) => throw new Xunit.Sdk.XunitException("no name asked after a cancel");
        Click(Item(CanvasMenu(w), "Create overview from zone"));
        Assert.True(w.Panel.InZoneMode);
        w.Panel.ZoneDragFrom(4, 1);
        w.Panel.ZoneDragTo(7, 2);
        PressEscape(w);
        Assert.False(w.Panel.InZoneMode);
        w.Panel.DropZone();                               // a release after the cancel reports nothing
        Assert.Equal(before, JsonSerializer.Serialize(w.Panel.Grid));

        Click(Item(CanvasMenu(w), "Create overview from zone"));
        LockItem(w).IsChecked = true;
        Assert.False(w.Panel.InZoneMode);
        Assert.False(w.MenuItemNamed("Create overview from zone").IsEnabled);   // disabled while locked
    });

    [Fact]
    public void Create_overview_from_zone_saves_it_and_groups_the_cards_in_one_undo_step() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        string? suggested = null;
        w.NamePrompt = (_, initial, validate) =>
        {
            suggested = initial;
            Assert.Null(validate("GPU 1 cooling"));
            Assert.NotNull(validate("  "));
            return "GPU 1 cooling";
        };
        Click(Item(CanvasMenu(w), "Create overview from zone"));
        w.Panel.ZoneDragFrom(5, 1);                       // only part of the load card, and the fan card
        w.Panel.ZoneDragTo(6, 1);
        w.Panel.DropZone();
        Refresh(w);

        Assert.Equal("Overview 1", suggested);
        var zone = Assert.Single(w.Panel.Cards);
        Assert.True(zone.IsZone);
        Assert.Equal((4, 1, 4, 2), (zone.Card.Col, zone.Card.Row, zone.Card.W, zone.Card.H));
        Assert.Equal("GPU 1 cooling", zone.Card.Name);
        var saved = Assert.Single(PanelSettings.Load(FilePath).Overviews!);    // saved at once, not at the next lock
        Assert.Equal("GPU 1 cooling", saved.Name);
        Assert.Equal(["gpu1.load", "gpu1.fan"], saved.Cards.Select(c => c.Content));

        Assert.True(w.Undo());
        Refresh(w);
        Assert.Equal(["gpu1.load", "gpu1.fan"], w.Panel.Cards.Select(c => c.Card.Content));
        Assert.Single(PanelSettings.Load(FilePath).Overviews!);                // Undo keeps the saved overview
    });

    [Fact]
    public void A_zone_over_free_cells_or_a_cancelled_name_creates_nothing() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        var before = JsonSerializer.Serialize(w.Panel.Grid);
        w.NamePrompt = (_, _, _) => throw new Xunit.Sdk.XunitException("no name asked for an empty zone");
        Click(Item(CanvasMenu(w), "Create overview from zone"));
        w.Panel.ZoneDragFrom(0, 0);
        w.Panel.ZoneDragTo(2, 3);
        w.Panel.DropZone();
        Assert.Equal(before, JsonSerializer.Serialize(w.Panel.Grid));

        w.NamePrompt = (_, _, _) => null;                 // Cancel in the name dialog
        Click(Item(CanvasMenu(w), "Create overview from zone"));
        w.Panel.ZoneDragFrom(4, 1);
        w.Panel.DropZone();
        Assert.Equal(before, JsonSerializer.Serialize(w.Panel.Grid));
        Assert.Null(PanelSettings.Load(FilePath).Overviews);
    });

    [Fact]
    public void A_saved_overview_is_placed_from_a_free_cells_menu() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        Assert.False(Item(Item(CanvasMenu(w, CellAt(w, 0, 0)), CardCatalog.ZoneGroup), "(none)").IsEnabled);
        Assert.True(w.CreateOverview((4, 1, 4, 1), "GPU 1 cooling"));
        Refresh(w);

        Click(Item(Item(CanvasMenu(w, CellAt(w, 10, 2)), CardCatalog.ZoneGroup), "GPU 1 cooling"));
        Refresh(w);
        var copies = w.Panel.Cards.Where(c => c.IsZone).ToList();
        Assert.Equal(2, copies.Count);
        Assert.Equal((10, 2, 4, 2), (copies[1].Card.Col, copies[1].Card.Row, copies[1].Card.W, copies[1].Card.H));
        Assert.Equal(["gpu1.load", "gpu1.fan"], copies[1].ZoneViews.Select(v => v.Card.Content));

        // no room: the last column has 1 free column, the overview needs 4
        var before = JsonSerializer.Serialize(w.Panel.Grid);
        Click(Item(Item(CanvasMenu(w, CellAt(w, w.Panel.Grid.Columns - 1, 0)), CardCatalog.ZoneGroup), "GPU 1 cooling"));
        Assert.Equal(before, JsonSerializer.Serialize(w.Panel.Grid));
    });

    [Fact]
    public void My_overviews_are_renamed_and_deleted_also_while_locked_and_copies_stay() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        Assert.False(Item(w.MenuItemNamed("My overviews"), "(none)").IsEnabled);
        Assert.True(w.CreateOverview((4, 1, 4, 1), "Overview 1"));
        Assert.True(w.PlaceOverview(PanelSettings.Load(FilePath).Overviews![0], 10, 2));
        LockItem(w).IsChecked = true;
        var placed = JsonSerializer.Serialize(w.Panel.Grid);

        var entry = Item(w.MenuItemNamed("My overviews"), "Overview 1");
        Assert.True(Item(entry, "Rename…").IsEnabled && Item(entry, "Delete").IsEnabled);
        w.NamePrompt = (_, initial, validate) =>
        {
            Assert.Equal("Overview 1", initial);
            Assert.Null(validate("Overview 1"));          // its own name is not a duplicate
            return "Thermals strip";
        };
        Click(Item(entry, "Rename…"));
        Assert.Equal(["Thermals strip"], PanelSettings.Load(FilePath).Overviews!.Select(o => o.Name));
        Assert.Equal(["Thermals strip"], Headers(w.MenuItemNamed("My overviews")));

        Click(Item(Item(w.MenuItemNamed("My overviews"), "Thermals strip"), "Delete"));
        Assert.Null(PanelSettings.Load(FilePath).Overviews);
        Assert.Equal(placed, JsonSerializer.Serialize(w.Panel.Grid));   // the copies on the canvas are unchanged
    });

    [Fact]
    public void A_zone_card_has_its_own_menu_and_ungroups_in_one_step() => TestUi.Run(() =>
    {
        var w = WithCoolingCards(Open());
        Assert.True(w.CreateOverview((4, 1, 4, 1), "GPU 1 cooling"));
        Refresh(w);
        var zone = w.Panel.Cards.Single();
        var menu = w.TargetMenuFor(zone.ZoneViews[0])!;   // a click on one of its cards is a click on the zone card
        Assert.Equal(["GPU 1 cooling", "Rename…", "Plain (no background)", "Duplicate", "Ungroup", "Remove", "Panel menu…"], Headers(menu));

        w.NamePrompt = (_, _, _) => "Cooling";
        Click(Item(menu, "Rename…"));
        Refresh(w);
        Assert.Equal("Cooling", w.Panel.Cards.Single().Card.Name);
        Assert.Equal(["GPU 1 cooling"], PanelSettings.Load(FilePath).Overviews!.Select(o => o.Name));   // the saved overview keeps its name

        Click(Item(w.TargetMenuFor(w.Panel.Cards.Single())!, "Ungroup"));
        Refresh(w);
        Assert.Equal(["gpu1.load", "gpu1.fan"], w.Panel.Cards.Select(c => c.Card.Content));
        Assert.Equal((4, 1), (w.Panel.Cards.First().Card.Col, w.Panel.Cards.First().Card.Row));
        Assert.Equal((6, 1), (w.Panel.Cards.Last().Card.Col, w.Panel.Cards.Last().Card.Row));
        Assert.True(w.Undo());
        Refresh(w);
        Assert.True(w.Panel.Cards.Single().IsZone);
    });
}
