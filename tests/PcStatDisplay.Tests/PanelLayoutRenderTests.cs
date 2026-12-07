using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PcStatDisplay.Controls;
using PcStatDisplay.Layout;
using PcStatDisplay.Models;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Tests;

/// <summary>
/// Renders the whole panel with mock, all-missing and worst-case values and checks the large-layout rules:
/// text ≥ 24 px, main values (Tag "main") ≥ 40 px, no text overlapping other text or leaving its card, bars ≥ 8 px,
/// no big empty areas. Text is compared by its ink (glyph outlines, run by run), not its layout box.
/// </summary>
public class PanelLayoutRenderTests
{
    const double MinText = 24, MinMain = 40, MinBar = 8, MaxEmpty = 40;
    static readonly Rect Header = new(0, 0, 1280, 50);

    static void Sta(Action action) => TestUi.Run(action);

    /// <summary>
    /// "values" or "values/grid". Values: mock, missing (all "--"), max (worst case). Grids: the default (locked), or
    /// unlocked: "empty" (27 free cells), "tilesN" (every cell a 1×1 single reading, cycling through the catalogue from
    /// reading N), or "content@WxH" (one card of that content and size, the other cells free).
    /// </summary>
    public static TheoryData<string> Cases()
    {
        var cases = new TheoryData<string>
        {
            "mock", "missing", "max", "mock/empty", "max/tiles0", "max/tiles27", "missing/tiles0",
            "mock/blank", "max/bars-all", "max/bars-right", "max/bars-footer", "missing/bars-all", "max/plain", "missing/plain-unlocked",
        };
        string[] sizes = ["2x1", "2x2", "3x5", "4x2", "4x3", "6x4", "8x5", "9x5"];
        foreach (var id in new[] { "overview.cpu", "overview.gpu1", "overview.gpu2", "overview.fans", "overview.storage", "overview.network" })
            foreach (var size in sizes) cases.Add($"max/{id}@{size}");
        foreach (var id in new[] { "cpu.load", "gpu2.limit", "drive1.used", "temp.tctl", "net.down", "lmstudio.model", "sys.uptime" })
            foreach (var size in new[] { "2x1", "2x2", "4x3", "9x5" }) cases.Add($"max/{id}@{size}");
        foreach (var id in new[] { "overview.cpu", "overview.gpu1", "overview.gpu2" })
            foreach (var size in new[] { "8x5", "9x5", "4x5", "2x5" }) cases.Add($"max/{id}+slots@{size}");
        // head stats showing other readings (every reading of the catalogue in every stat position, worst case)
        int n = SensorCatalog.All.Count;
        for (int k = 0; k < n; k += 3) cases.Add($"max/overview.cpu+head{k}@6x4");
        for (int k = 0; k < n; k += 5) cases.Add($"max/overview.gpu1+head{k}@6x4");
        for (int k = 0; k < n; k += 2) cases.Add($"max/overview.gpu2+head{k}@4x3");
        cases.Add("missing/overview.gpu1+head30@6x4");
        cases.Add("max/overview.gpu1+headempty@6x4");
        cases.Add("max/overview.cpu+headempty@4x3");
        cases.Add("max/overview.cpu+head40+slots@8x5");
        foreach (var preset in LayoutPresets.All)   // every layout preset, worst case and missing, unlocked and locked
            foreach (var values in new[] { "max", "missing" })
            {
                cases.Add($"{values}/preset-{preset.Id}");
                cases.Add($"{values}/preset-{preset.Id}-locked");
            }
        foreach (var size in CellSizes.All)   // every bar placeholder filled, on every cell size
            foreach (var bars in new[] { "bars-all", "bars-right" })
                foreach (var values in new[] { "max", "missing" })
                    cases.Add($"{values}/{bars}~{size}");
        foreach (var preset in LayoutPresets.All)   // every preset converted to the other cell sizes
            foreach (var size in new[] { CellSize.ExtraSmall, CellSize.Small, CellSize.Large, CellSize.ExtraLarge })
                cases.Add($"max/preset-{preset.Id}~{size}");
        foreach (var size in CellSizes.All)   // the default layout, with its extras where cells are free
            foreach (var values in new[] { "max", "missing" }) cases.Add($"{values}/default~{size}");
        foreach (var size in new[] { "2x1", "4x1", "4x2", "9x5" }) cases.Add($"max/text@{size}");   // an empty text card
        cases.Add("max/textcard");                                                                // long text on two lines
        cases.Add("max/renamed");                                                                 // long renamed labels
        foreach (var values in new[] { "max", "missing" }) { cases.Add($"{values}/gauges-bar"); cases.Add($"{values}/gauges-bar-localai"); } cases.Add("max/gaugeonly"); foreach (var v in new[] { "max", "missing" }) { cases.Add($"{v}/memory-ring"); cases.Add($"{v}/memory-ring-localai"); } cases.Add("max/memory-bar-localai"); cases.Add("max/memory-total"); cases.Add("missing/memory-total"); cases.Add("max/memory-total-localai"); cases.Add("max/temps-small"); foreach (var v in new[] { "max", "missing" }) { cases.Add($"{v}/all-strips"); cases.Add($"{v}/all-minis"); } cases.Add("missing/temps-small"); cases.Add("max/maxes"); cases.Add("missing/maxes"); cases.Add("max/maxes-gauges"); cases.Add("missing/maxes-gauges"); cases.Add("missing/gaugeonly");   // gauges drawn as bars
        cases.Add("missing/overview.gpu1+slots@9x5");
        cases.Add("missing/overview.gpu1@6x4");
        cases.Add("missing/cpu.load@4x3");
        // every variant at its minimum size on the other cell sizes (Extra small, Small, Large, Extra large), with a header bar and
        // with a vertical bar too; plus each content's default size, and an overview with a reading placed beside its head
        foreach (var size in new[] { CellSize.ExtraSmall, CellSize.Small, CellSize.Large, CellSize.ExtraLarge })
            foreach (var bars in new[] { "hdr", "side" })
                foreach (var id in new[] { "overview.cpu", "overview.gpu1", "overview.fans", "overview.storage", "overview.network",
                                           "cpu.load", "temp.tctl", "lmstudio.model", "sys.uptime" })
                {
                    var c = CardCatalog.Find(id)!;
                    var forms = c.Variants.Select(v => v.Name).Append("default");
                    if (c.Kind is CardKind.Cpu or CardKind.Gpu1) forms = forms.Append("wide");
                    foreach (var form in forms) cases.Add($"max/cell-{size}-{bars}-{id}-{form}");
                }
        return cases;
    }

    /// <summary>Every bar placeholder filled, cycling through the readings from <paramref name="k"/>.</summary>
    static PanelBars Filled(PanelBars bars, int k, CellSize size = CellSize.Medium)
    {
        // every bar filled with readings of their usual length (the last one shorter where the bar ends), cycling
        // through the catalogue from reading k; strips also get a reading of the smallest width
        foreach (var kind in new[] { BarKind.Header, BarKind.Footer, BarKind.Side })
        {
            if (!bars.IsOn(kind)) continue;
            int n = bars.Length(kind, size);
            for (int cell = 0; cell < n; cell++)
            {
                if (!bars.IsFree(kind, cell, size)) continue;
                var next = bars.AddItem(kind, SensorCatalog.All[k++ % SensorCatalog.All.Count].Id, cell, size);
                if (kind != BarKind.Side && cell == 0 && next != bars)
                    next = next.ReframeItem(kind, next.ItemsOf(kind).Count - 1, 0, PanelBars.MinLength(kind, size), size);
                bars = next;
            }
        }
        return bars;
    }

    /// <summary>A layout written with the former bars on the grid they leave, as cards and separators.</summary>
    static CardGrid Sep(CardGrid grid, PanelBars bars, GridGeometry? from = null) =>
        BarLayout.ToSeparators(grid, bars, from ?? BarLayout.For(bars.Settle(grid.CellSize), grid.CellSize).Grid, grid.CellSize);

    static (CardGrid Grid, bool Locked) LayoutOf(string name)
    {
        string kind = name.Contains('/') ? name[(name.IndexOf('/') + 1)..] : "default";
        if (kind == "blank") return (CardGrid.Empty, false);
        if (kind.StartsWith("cell-")) return CellCase(kind);
        if (kind.StartsWith("bars-") && kind.IndexOf('~') is var at and > 0)   // "bars-{all|right}~{cell size}": every placeholder filled
        {
            var size = Enum.Parse<CellSize>(kind[(at + 1)..]);
            var barsOn = kind.StartsWith("bars-all") ? new PanelBars(true, true, SideBar.Left) : new PanelBars(true, false, SideBar.Right);
            var filledBars = Filled(barsOn, kind.StartsWith("bars-all") ? 7 : 31, size);
            return (Sep(CardGrid.Default with { CellSize = size }, filledBars, BarLayout.AuthoredGrid(filledBars)), kind.StartsWith("bars-all"));
        }
        if (kind.StartsWith("preset-") && kind.IndexOf('~') is var tilde and > 0)   // "preset-{id}~{cell size}", unlocked
        {
            var converted = LayoutPresets.All.Single(p => p.Id == kind[7..tilde]);
            return (converted.On(Enum.Parse<CellSize>(kind[(tilde + 1)..])), false);
        }
        if (kind.StartsWith("preset-"))
        {
            bool lockedPreset = kind.EndsWith("-locked");
            string pid = kind[7..^(lockedPreset ? 7 : 0)];
            return (LayoutPresets.All.Single(p => p.Id == pid).On(CellSize.Medium), lockedPreset);
        }
        if (kind == "bars-all") return (Sep(CardGrid.Default, Filled(new PanelBars(true, true, SideBar.Left), 0), BarLayout.AuthoredGrid(new PanelBars(true, true, SideBar.Left))), true);
        if (kind == "bars-right") return (Sep(CardGrid.Default, Filled(new PanelBars(true, false, SideBar.Right), 20), BarLayout.AuthoredGrid(new PanelBars(true, false, SideBar.Right))), false);
        if (kind == "bars-footer") return (Sep(CardGrid.Default, Filled(new PanelBars(Footer: true), 40), BarLayout.AuthoredGrid(new PanelBars(Footer: true))), true);
        if (kind == "default") return (LayoutPresets.Default(CellSize.Medium), true);
        if (kind.StartsWith("default~")) return (LayoutPresets.Default(Enum.Parse<CellSize>(kind[8..])), true);   // with the extras where cells are free
        if (kind == "textcard")
            return (new CardGrid([new GridCard(CardCatalog.TextCardId, 0, 0, 6, 2) { Text = "Main workstation, upstairs office\nRTX 5060 Ti × 2" },
                new GridCard(CardCatalog.TextCardId, 6, 0, 2, 1) { Text = "Very long single line that cannot fit" }]), false);
        if (kind == "memory-ring")   // readings with a bar drawn as rings: memory (GB), VRAM, a fan, a load, at tile sizes
            return (new CardGrid([new("ram.used", 0, 0, 2, 2), new("gpu1.vram", 2, 0, 3, 3), new("fan.aio", 5, 0, 2, 2), new("cpu.load", 7, 0, 2, 2),
                new("ram.used", 9, 0, 6, 3), new("gpu2.vram", 15, 0, 3, 5)]).SetGaugeAll(GaugeShape.Ring), true);
        if (kind == "memory-total")   // memory with its total: tiles, a line, rings, a bar, the GPU card's VRAM row
            return (new CardGrid([new("ram.used", 0, 0, 3, 3), new("gpu1.vram", 3, 0, 3, 3) { Gauge = GaugeShape.Ring }, new("ram.used", 6, 0, 6, 2),
                new("gpu2.vram", 6, 2, 6, 2) { Gauge = GaugeShape.Ring }, new("ram.used", 12, 0, 6, 2) { Gauge = GaugeShape.Bar }, new("overview.gpu1", 0, 3, 7, 5)]
                ) is var t ? t with { Cards = t.Cards.Select(c => c with { ShowTotal = true }).ToList() } : t, true);
        if (kind == "maxes")   // value / maximum: temperatures, power, a fan, a load, drive speed, a strip, a group, a header separator
        {
            var g = new CardGrid([new("temp.cpu", 0, 0, 2, 2), new("gpu1.power", 2, 0, 2, 2), new("fan.aio", 4, 0, 2, 2), new("cpu.load", 6, 0, 2, 2),
                new("drive2.read", 8, 0, 3, 2), new("temp.tctl", 11, 0, 3, 1), new("temp.vrm", 11, 1, 3, 1) { Max = 110 },
                new("overview.storage", 0, 2, 8, 3), new("gpu1.temp", 14, 0, 4, 2),
                // fans on small cards with a gauge style, and a big ring
                new("fan.cpu", 8, 2, 4, 2) { Gauge = GaugeShape.Ring }, new("gpu1.fan", 12, 2, 3, 2) { Gauge = GaugeShape.Bar },
                new("gpu2.fan", 15, 2, 3, 3) { Gauge = GaugeShape.Ring }]);
            g = g with { Cards = g.Cards.Select(c => c with { ShowMax = true }).ToList() };
            return (Sep(g, PanelBars.StandardHeader), true);
        }
        if (kind == "maxes-gauges")   // the maximum at the gauge's end, on Extra small cells: small rings, bars, big rings, tiles with a bar
        {
            var g = new CardGrid([
                new("fan.cpu", 0, 0, 4, 2) { Gauge = GaugeShape.Ring }, new("gpu1.fan", 4, 0, 4, 2) { Gauge = GaugeShape.Bar },
                new("gpu2.fan", 8, 0, 4, 2), new("cpu.load", 12, 0, 4, 2) { Gauge = GaugeShape.Ring }, new("fan.aio", 16, 0, 5, 2) { Gauge = GaugeShape.Ring },
                new("drive1.used", 21, 0, 4, 2) { Gauge = GaugeShape.Bar }, new("gpu1.load", 25, 0, 5, 2) { Gauge = GaugeShape.Bar },
                new("fan.cpu", 0, 2, 5, 6) { Gauge = GaugeShape.Ring }, new("gpu1.fan", 5, 2, 5, 6) { Gauge = GaugeShape.Bar },
                new("cpu.load", 10, 2, 4, 4) { Gauge = GaugeShape.Ring }, new("fan.chassis3", 14, 2, 4, 4) { Gauge = GaugeShape.Bar },
                new("gpu2.load", 18, 2, 4, 3), new("fan.cpuopt", 22, 2, 4, 3) { Max = 3000 }], 30, 9, CellSize.ExtraSmall);
            return (g with { Cards = g.Cards.Select(c => c with { ShowMax = true }).ToList() }, true);
        }
        if (kind is "all-strips" or "all-minis")   // every reading, the CPU and GPU overviews and a text card at 3×1 or 2×2 Extra small cells
        {
            string variant = kind == "all-strips" ? "strip" : "mini";
            var contents = CardCatalog.All.Where(c => c.Kind is CardKind.Reading or CardKind.Cpu or CardKind.Gpu1 or CardKind.Gpu2 or CardKind.Text).ToList();
            var cards = new List<GridCard>();
            int col = 0, row = 0;
            foreach (var t in contents)
            {
                var s = CardContent.MinCells(t.Variants.First(v => v.PxW > 0 && (variant == "strip" ? v.PxH < 40 : v.PxH >= 40)), CellSize.ExtraSmall);
                if (col + s.W > 30) { col = 0; row += s.H; }
                cards.Add(new GridCard(t.Id, col, row, s.W, s.H) { Text = t.Kind == CardKind.Text ? "Hello" : null });
                col += s.W;
            }
            return (new CardGrid(cards, 30, 9, CellSize.ExtraSmall), true);
        }
        if (kind == "temps-small")   // every temperature at its smallest one-line and square sizes, on Extra small cells
        {
            var temps = CardCatalog.All.Where(c => c.Reading?.Group == "Temperatures").ToList();
            var cards = new List<GridCard>();
            int col = 0, row = 0;
            foreach (var t in temps)   // the strips, row after row
            {
                var s = CardContent.MinCells(t.Variants.Single(v => v.Name == "strip"), CellSize.ExtraSmall);
                if (col + s.W > 30) { col = 0; row++; }
                cards.Add(new GridCard(t.Id, col, row, s.W, s.H));
                col += s.W;
            }
            col = 0; row += 2;
            foreach (var t in temps)   // then the minis
            {
                var s = CardContent.MinCells(t.Variants.Single(v => v.Name == "mini"), CellSize.ExtraSmall);
                if (col + s.W > 30) { col = 0; row += 2; }
                cards.Add(new GridCard(t.Id, col, row, s.W, s.H));
                col += s.W;
            }
            return (new CardGrid(cards, 30, 9, CellSize.ExtraSmall), true);
        }
        if (kind == "memory-total-localai")   // the Local AI preset with totals: the RAM card, the GPU cards' VRAM readings
        {
            var p = LayoutPresets.All.Single(p => p.Id == "local-ai").On(CellSize.ExtraSmall);
            return (p with { Cards = p.Cards.Select(c => c with { ShowTotal = true }).ToList() }, true);
        }
        if (kind == "memory-bar-localai")
            return (LayoutPresets.All.Single(p => p.Id == "local-ai").On(CellSize.ExtraSmall).SetGaugeAll(GaugeShape.Bar), true);
        if (kind == "memory-ring-localai")
            return (LayoutPresets.All.Single(p => p.Id == "local-ai").On(CellSize.ExtraSmall).SetGaugeAll(GaugeShape.Ring), true);        if (kind == "gaugeonly")   // CPU and GPU cards with every head stat emptied: the gauge alone, readings beside it
        {
            var g = new CardGrid([new("overview.cpu", 0, 0, 8, 5), new("overview.gpu1", 8, 0, 6, 4) { Gauge = GaugeShape.Bar }]);
            foreach (int s in new[] { 0, 1, 2 }) g = g.SetHead(0, s, HeadStats.Cleared);
            foreach (int s in new[] { 0, 1, 2, 3, 4 }) g = g.SetHead(1, s, HeadStats.Cleared);
            g = g.AddInner(0, "temp.tctl", 4, 0).AddInner(0, "cpu.power", 4, 2);
            return (g, false);
        }        if (kind == "gauges-bar")   // every kind of gauge drawn as a bar: overview head and gauge, percentage readings
            return (new CardGrid([new("overview.cpu", 0, 0, 6, 4), new("overview.gpu1", 6, 0, 4, 3), new("cpu.load", 10, 0, 4, 3), new("drive1.used", 14, 0, 4, 3)])
                .SetGaugeAll(GaugeShape.Bar), true);
        if (kind == "gauges-bar-localai")
            return (LayoutPresets.All.Single(p => p.Id == "local-ai").On(CellSize.ExtraSmall).SetGaugeAll(GaugeShape.Bar), true);        if (kind == "renamed")
            return (new CardGrid([new GridCard("overview.cpu", 0, 0, 6, 4) { Labels = new Dictionary<string, string>
                { ["CPU TEMP"] = "Package temperature", ["POWER"] = "Package power draw", ["LOAD"] = "UTILISATION" } },
                new GridCard("temp.tctl", 6, 0, 2, 2) { Labels = new Dictionary<string, string> { [SensorCatalog.Find("temp.tctl")!.Name] = "Die temperature sensor" } }]), true);
        if (kind.StartsWith("plain"))   // the default layout with every card plain
        {
            var d = LayoutPresets.Default(CellSize.Medium);
            return (d with { Cards = d.Cards.Select(c => c with { Plain = !c.IsSeparator }).ToList() }, !kind.EndsWith("unlocked"));
        }
        var (grid, locked) = GridOf(kind);
        return (Sep(grid, PanelBars.StandardHeader), locked);
    }

    /// <summary>
    /// "cell-{size}-{hdr|side}-{content}-{form}": one unlocked card of the content on that cell size, at a variant's
    /// minimum size, at its default size ("default"), or ("wide") the head plus a reading placed to its right.
    /// </summary>
    static (CardGrid Grid, bool Locked) CellCase(string kind)
    {
        var p = kind.Split('-');
        var size = Enum.Parse<CellSize>(p[1]);
        var bars = p[2] == "side" ? new PanelBars(Header: true, Side: SideBar.Left) : PanelBars.StandardHeader;
        var content = CardCatalog.Find(p[3])!;
        var g = BarLayout.For(bars.Settle(size), size).Grid;
        var (w, h) = p[4] switch
        {
            "default" => content.DefaultSizeFor(size),
            "wide" => CardContent.MinCells(content.Variants[^1], size),
            _ => CardContent.MinCells(content.Variants.Single(v => v.Name == p[4]), size),
        };
        if (p[4] == "wide") w += CellScale.MinCard(size).W;
        var grid = new CardGrid([new GridCard(p[3], 0, 0, Math.Min(w, g.Columns), Math.Min(h, g.Rows))], g.Columns, g.Rows, size)
            .WithBounds(g);
        if (p[4] == "wide")
        {
            var head = grid.Cards[0].HeadSize!.Value;
            var next = grid.AddInner(0, "temp.tctl", head.W, 0);
            Assert.NotSame(grid, next);
            grid = next;
        }
        return (Sep(grid, bars), false);
    }

    static (CardGrid Grid, bool Locked) GridOf(string kind)
    {
        if (kind == "default") return (CardGrid.Default, true);
        if (kind == "empty") return (CardGrid.Empty, false);
        if (kind.StartsWith("tiles"))
        {
            int k = int.Parse(kind[5..]);
            var cards = new List<GridCard>();
            // every 2×1 block of the 18 × 5 grid a line, except the first two rows, which hold 2×2 tiles
            for (int c = 0; c + 1 < GridGeometry.DefaultColumns; c += 2)
                cards.Add(new(SensorCatalog.All[k++ % SensorCatalog.All.Count].Id, c, 0, 2, 2));
            for (int r = 2; r < GridGeometry.DefaultRows; r++)
                for (int c = 0; c + 1 < GridGeometry.DefaultColumns; c += 2)
                    cards.Add(new(SensorCatalog.All[k++ % SensorCatalog.All.Count].Id, c, r, 2, 1));
            return (new CardGrid(cards), false);
        }
        var (id, size) = (kind[..kind.IndexOf('@')], kind[(kind.IndexOf('@') + 1)..]);
        int w = size[0] - '0', h = size[2] - '0';
        bool filled = id.EndsWith("+slots");   // every placeholder filled, cycling through the readings
        if (filled) id = id[..^6];
        List<string?>? head = null;            // "+headN": every head stat another reading, from reading N
        if (id.IndexOf("+head") is var at and >= 0)
        {
            string from = id[(at + 5)..];
            id = id[..at];
            head = from == "empty"   // "+headempty": every other stat emptied
                ? Enumerable.Range(0, HeadStats.Count(id)).Select(i => i % 2 == 0 ? HeadStats.Cleared : null).ToList()
                : Enumerable.Range(0, HeadStats.Count(id)).Select(i => (string?)SensorCatalog.All[(int.Parse(from) + i) % SensorCatalog.All.Count].Id).ToList();
        }
        var card = new GridCard(id, 0, 0, w, h, null, head);
        if (filled)   // the free area filled greedily with 2×2, then 2×1 readings, cycling through the catalogue
        {
            int k = 0;
            var grid = new CardGrid([card]);
            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                {
                    if (!grid.Cards[0].InnerFree(c, r)) continue;
                    string reading = SensorCatalog.All[k++ % SensorCatalog.All.Count].Id;
                    var next = grid.AddInner(0, reading, c, r);
                    if (next == grid) continue;
                    int last = next.Cards[0].Inner!.Count - 1;
                    var item = next.Cards[0].Inner![last];
                    grid = next.ReframeInner(0, last, item.Col, item.Row, 2, 2) is var tall && tall != next ? tall : next;
                }
            card = grid.Cards[0];
        }
        return (new CardGrid([card]), filled);
    }

    static MainViewModel Model(string name)
    {
        var vm = new MainViewModel();
        if (name == "missing")
        {
            vm.ApplySnapshot(PanelSnapshot.Empty, Peaks.None);
            vm.ApplyModel(new LmStudioState.Offline());
        }
        else if (name == "max")
        {
            // Highest plausible readings (RTX 5060 Ti ≤ 180 W, 9950X3D ≤ ~230 W, with margin).
            var gpu = new GpuReading(Load: 100, Temp: 105, MemoryTemp: 110, Power: 250, PowerLimit: 100, VramUsedMb: 16384, FanRpm: 9999, ClockGHz: 9.99);
            var drive = new DriveReading(UsedPercent: 100, FreeGb: 9999, ReadMBs: 9999.9, WriteMBs: 9999.9, Temp: 105);
            vm.ApplySnapshot(new PanelSnapshot
            {
                CpuLoad = 100, CpuTemp = 105, CpuTctl = 105, Ccd1Temp = 105, Ccd2Temp = 105, CpuClockGHz = 9.99,
                CpuCoreLoads = Enumerable.Repeat<double?>(100, SensorCatalog.CoreCount).ToList(), CpuPower = 300, BoardTemp = 105, VrmTemp = 105,
                MemoryUsedMb = 65536, Gpu1 = gpu, Gpu2 = gpu, Drive1 = drive, Drive2 = drive,
                NetDownKBs = 125000, NetUpKBs = 125000,
                FanAio = 9999, FanCpu = 9999, FanCpuOpt = 9999, FanChassis3 = 9999, FanChassis5 = 9999,
            }, new Peaks(100, 100, 100, 100, 100, 100));
            vm.ApplyModel(new LmStudioState.Loaded(new string('w', 30) + "-instruct-" + new string('m', 20), "Q8_K_XL", 131072));
            vm.ApplyClock(new DateTime(2026, 12, 31, 12, 59, 59), new TimeSpan(12, 23, 59, 59));
        }
        return vm;
    }

    static PanelView Render(string name)
    {
        var view = new PanelView { DataContext = Model(name.Split('/')[0]) };
        var (grid, locked) = LayoutOf(name);
        view.Apply(grid, locked);
        view.Measure(new Size(1280, 400));
        view.Arrange(new Rect(0, 0, 1280, 400));
        view.UpdateLayout();

        var bmp = new RenderTargetBitmap(1280, 400, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(view);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(Path.Combine(Path.GetTempPath(), $"pcstat-panel-{name.Replace('/', '-')}.png"));
        png.Save(fs);
        return view;
    }

    static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            yield return child;
            foreach (var d in Descendants(child)) yield return d;
        }
    }

    /// <summary>Laid out and not hidden (IsVisible is always false off-screen, without a window).</summary>
    static bool Shown(FrameworkElement e) => e.Visibility == Visibility.Visible && e.ActualWidth > 0 && e.ActualHeight > 0;

    static Rect Box(FrameworkElement e, Visual root) =>
        e.TransformToAncestor(root).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));

    /// <summary>The glyph outlines of a TextBlock (each Run with its own size and weight), in panel coordinates.</summary>
    static Rect Ink(TextBlock tb, Visual root)
    {
        var runs = tb.Inlines.OfType<Run>().ToList();
        string text = runs.Count > 0 ? string.Concat(runs.Select(r => r.Text)) : tb.Text;
        if (string.IsNullOrEmpty(text)) return Rect.Empty;
        var ft = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(tb.FontFamily, tb.FontStyle, tb.FontWeight, tb.FontStretch), tb.FontSize, Brushes.White, null,
            TextFormattingMode.Display, 1.0);
        int at = 0;
        foreach (var r in runs)
        {
            ft.SetFontSize(r.FontSize, at, r.Text.Length);
            ft.SetFontWeight(r.FontWeight, at, r.Text.Length);
            at += r.Text.Length;
        }
        double inner = tb.ActualWidth - tb.Padding.Left - tb.Padding.Right;
        double x = tb.Padding.Left + tb.TextAlignment switch
        {
            TextAlignment.Center => (inner - ft.WidthIncludingTrailingWhitespace) / 2,
            TextAlignment.Right => inner - ft.WidthIncludingTrailingWhitespace,
            _ => 0,
        };
        if (tb.TextWrapping != TextWrapping.NoWrap || tb.TextTrimming != TextTrimming.None)
        {
            // Wrapping or trimmed text (placeholder hint, long model name): lay it out like the TextBlock does.
            ft.MaxTextWidth = Math.Max(1, inner);
            if (double.IsFinite(tb.MaxHeight)) ft.MaxTextHeight = tb.MaxHeight;
            ft.Trimming = tb.TextTrimming;
            if (tb.TextWrapping == TextWrapping.NoWrap) ft.MaxLineCount = 1;
            ft.TextAlignment = tb.TextAlignment;
            var wrapped = ft.BuildGeometry(new Point(tb.Padding.Left, tb.Padding.Top)).Bounds;
            return wrapped.IsEmpty ? Rect.Empty : tb.TransformToAncestor(root).TransformBounds(wrapped);
        }
        // A TextBlock clips what doesn't fit its box: text wider than the box is cut off on screen.
        Assert.True(ft.WidthIncludingTrailingWhitespace <= inner + 1,
            $"'{text}' is {ft.WidthIncludingTrailingWhitespace:0} px wide but its box is {inner:0} px: it is cut off");
        var ink = ft.BuildGeometry(new Point(x, tb.Padding.Top)).Bounds;
        if (ink.IsEmpty) return Rect.Empty;
        return tb.TransformToAncestor(root).TransformBounds(ink);
    }

    static List<Rect> Cards(PanelView view) =>
        Descendants(view).OfType<Border>().Where(b => b.CornerRadius.TopLeft >= 10 && Shown(b)).Select(b => Box(b, view)).ToList();

    /// <summary>Where text may sit: the cards and, while unlocked, the free cells (their "Click to add").</summary>
    static List<Rect> Containers(PanelView view) =>
    [
        .. Cards(view), .. view.FreeCells.Select(f => Box(f, view)),
        .. view.SeparatorViews.SelectMany(s => s.ReadingRects.Concat(s.InnerCells).Select(r => s.TransformToAncestor(view).TransformBounds(r))),
    ];

    static Rect Container(Rect r, List<Rect> cards)
    {
        var centre = new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        // the smallest container: a reading placed inside a CPU / GPU card is checked against its own small card
        var inside = cards.Where(c => c.Contains(centre)).OrderBy(c => c.Width * c.Height).ToList();
        if (inside.Count > 0) return inside[0];
        return Header.Contains(centre) ? Header : Rect.Empty;
    }

    [Theory, MemberData(nameof(Cases))]
    public void Text_is_readable(string name) => Sta(() =>
    {
        var view = Render(name);
        var all = Descendants(view).ToList();
        var texts = all.OfType<TextBlock>().Where(Shown).ToList();
        Assert.True(texts.Count > 4, $"only {texts.Count} texts found");

        foreach (var tb in texts)
        {
            Assert.True(tb.FontSize >= MinText, $"'{tb.Text}' is {tb.FontSize:0.##} px");
            foreach (var r in tb.Inlines.OfType<Run>())
                Assert.True(r.FontSize >= MinText, $"'{r.Text}' in '{tb.Text}' is {r.FontSize:0.##} px");
        }

        // Main values: temperatures, power, RAM / VRAM used, clock, RPM (Tag "main"), and the load gauges.
        var main = texts.Where(t => Equals(t.Tag, "main")).ToList();
        if (!name.Contains('/'))   // the default layout: 3 CPU + 5 per GPU (the 2×1 lines use 32 px values)
            Assert.True(main.Count >= 13, $"only {main.Count} main values found");
        foreach (var tb in main) Assert.True(tb.FontSize >= MinMain, $"main value '{tb.Text}' is {tb.FontSize:0.##} px");
        foreach (var g in all.OfType<RingGauge>())
        {
            Assert.True(g.ValueFontSize >= MinMain, "gauge value");
            Assert.True(Text.Pt(g.UnitPt) >= MinText, "gauge label");
        }

        foreach (var bar in all.OfType<MeterBar>().Where(Shown))
            Assert.True(bar.ActualHeight >= MinBar, $"bar is {bar.ActualHeight} px");
    });

    [Theory, MemberData(nameof(Cases))]
    public void Nothing_overlaps_or_leaves_its_card(string name) => Sta(() =>
    {
        var view = Render(name);
        var cards = Cards(view);
        var containers = Containers(view);
        var canvas = new Rect(0, 0, 1280, 400);
        var texts = Descendants(view).OfType<TextBlock>().Where(Shown)
            .Select(tb => (tb.Text, Ink: Ink(tb, view))).Where(t => !t.Ink.IsEmpty).ToList();
        var layout = LayoutOf(name);
        int expected = layout.Grid.WithBounds(CanvasGeometry.For(layout.Grid.CellSize).Grid).Cards.Count;
        int top = view.Cards.Count();   // the canvas's cards (readings placed inside a card are cards too, in `cards`)
        Assert.True(top == expected, $"expected {expected} cards, found {top}");
        Assert.True(texts.Count > 4, $"only {texts.Count} texts found");

        foreach (var (text, ink) in texts)
        {
            Assert.True(canvas.Contains(ink), $"'{text}' leaves the panel: {ink}");
            var card = Container(ink, containers);
            Assert.False(card.IsEmpty, $"'{text}' is in no card: {ink}");
            var inner = Rect.Inflate(card, -1, -1);
            Assert.True(inner.Contains(ink), $"'{text}' leaves its card {card}: {ink}");
        }

        for (int i = 0; i < texts.Count; i++)
            for (int j = i + 1; j < texts.Count; j++)
                Assert.False(texts[i].Ink.IntersectsWith(texts[j].Ink) && Overlap(texts[i].Ink, texts[j].Ink),
                    $"'{texts[i].Text}' {texts[i].Ink} overlaps '{texts[j].Text}' {texts[j].Ink}");

        foreach (var e in Descendants(view).OfType<FrameworkElement>().Where(e => e is MeterBar or RingGauge && Shown(e)))
        {
            var r = Box(e, view);
            var card = Container(r, containers);
            Assert.True(!card.IsEmpty && Rect.Inflate(card, 0.5, 0.5).Contains(r), $"{e.GetType().Name} at {r} leaves its card");
        }
    });

    /// <summary>A real overlap, not two boxes that merely touch.</summary>
    static bool Overlap(Rect a, Rect b)
    {
        var i = Rect.Intersect(a, b);
        return !i.IsEmpty && i.Width > 0.5 && i.Height > 0.5;
    }

    [Fact]
    public void Cards_have_no_big_empty_area() => Sta(() =>
    {
        var view = Render("mock");
        var all = Descendants(view).OfType<FrameworkElement>().Where(Shown).ToList();
        var big = Cards(view).Where(c => c.Height > 150).ToList();   // the three overviews
        Assert.Equal(3, big.Count);
        foreach (var card in big)
        {
            var inside = all.Where(e => e is TextBlock or MeterBar or RingGauge)
                .Select(e => e is TextBlock tb ? Ink(tb, view) : Box(e, view))
                .Where(r => !r.IsEmpty && card.Contains(new Point(r.X + r.Width / 2, r.Y + r.Height / 2)))
                .ToList();
            Assert.True(inside.Count > 5, $"card {card} has {inside.Count} elements");
            double bottom = inside.Max(r => r.Bottom);
            Assert.True(card.Bottom - bottom <= MaxEmpty, $"card {card} is empty for {card.Bottom - bottom:0} px at the bottom");
        }
    });

    [Fact]
    public void A_zone_card_draws_its_cards_at_their_cells_and_takes_their_clicks() => Sta(() =>
    {
        var zone = new GridCard(CardCatalog.ZoneId, 4, 1, 4, 2, Inner: [new("gpu1.load", 0, 0, 2, 2), new("gpu1.fan", 2, 0, 2, 1)]) { Name = "GPU 1 cooling" };
        var grid = new CardGrid([zone]);
        var view = new PanelView { DataContext = Model("max") };
        view.Apply(grid, locked: false);
        view.Measure(new Size(1280, 400));
        view.Arrange(new Rect(0, 0, 1280, 400));
        view.UpdateLayout();
        var bmp = new RenderTargetBitmap(1280, 400, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(view);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var fs = File.Create(Path.Combine(Path.GetTempPath(), "pcstat-panel-zone.png"))) png.Save(fs);

        var card = Assert.Single(view.Cards);
        Assert.True(card.IsZone);
        Assert.Equal("GPU 1 cooling", card.ToolTip);
        var g = view.Geometry.Grid;
        Assert.Equal(["gpu1.load", "gpu1.fan"], card.ZoneViews.Select(v => v.Card.Content));
        for (int k = 0; k < 2; k++)
        {
            var expected = g.Rect(zone.Inner![k] with { Col = zone.Col + zone.Inner[k].Col, Row = zone.Row + zone.Inner[k].Row });
            var actual = Box(card.ZoneViews[k], view);
            Assert.True(Math.Abs(actual.X - expected.X) < 0.5 && Math.Abs(actual.Y - expected.Y) < 0.5
                && Math.Abs(actual.Width - expected.Width) < 0.5 && Math.Abs(actual.Height - expected.Height) < 0.5,
                $"zone card {k} at {actual}, expected {expected}");
        }
        Assert.Empty(view.Grips);                                                  // a zone card is never resized
        Assert.DoesNotContain(Descendants(card).OfType<FreeCell>(), _ => true);    // nor shows free cells

        // a click in an inner card resolves to the zone card's target
        foreach (var inner in card.ZoneViews)
        {
            var r = Box(inner, view);
            var hit = VisualTreeHelper.HitTest(view, new Point(r.X + r.Width / 2, r.Y + r.Height / 2))?.VisualHit;
            CanvasTarget? target = null;
            for (var d = hit; d is not null && target is null; d = VisualTreeHelper.GetParent(d))
                if (d is FrameworkElement { Tag: CanvasTarget t }) target = t;
            Assert.Equal(new CanvasTarget.Card(0), target);
        }
    });
}
