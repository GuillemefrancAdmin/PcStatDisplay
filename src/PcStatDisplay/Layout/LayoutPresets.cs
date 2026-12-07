namespace PcStatDisplay.Layout;

/// <summary>
/// A ready-made layout for one use, written as the former bars (with their readings) and cards on the grid those bars
/// left (<see cref="BarLayout.AuthoredGrid"/>). <see cref="On"/> gives it as cards and separators on today's grid.
/// </summary>
public sealed record LayoutPreset(string Id, string Name, string Tooltip, CardGrid Grid, PanelBars Bars)
{
    /// <summary>
    /// A preset written directly as cards, separators and lines on its own cell size (<see cref="CardGrid.CellSize"/>,
    /// no margin), rather than as former bars: <see cref="Grid"/> is then that grid and <see cref="Bars"/> none.
    /// </summary>
    public bool IsNative { get; init; }

    /// <summary>A preset written as a grid of today's cards, separators and lines on <paramref name="grid"/>'s cell size.</summary>
    public static LayoutPreset FromGrid(string id, string name, string tooltip, CardGrid grid) =>
        new(id, name, tooltip, grid, PanelBars.None) { IsNative = true };

    /// <summary>The grid a native preset was written on (its cell size, no margin).</summary>
    public GridGeometry AuthoredOn => CanvasGeometry.For(Grid.CellSize, null).Grid;

    /// <summary>The preset on <paramref name="size"/> cells: each bar a separator at its place, the cards converted past them
    /// (a native preset: converted from the cells it was written on).</summary>
    public CardGrid On(CellSize size, Action<string>? warn = null)
    {
        if (!IsNative) return BarLayout.ToSeparators(Grid, Bars, BarLayout.AuthoredGrid(Bars), size, warn);
        var to = CanvasGeometry.For(size).Grid;
        return Grid.ConvertTo(AuthoredOn, to, warn) with { CellSize = size, Columns = to.Columns, Rows = to.Rows };
    }
}

/// <summary>
/// The layouts offered in Canvas ▸ Layout presets. Each grid is sized for its bars (18 × 5 under a header bar, 18 × 4
/// with a header and a footer, 18 × 5 with no bars) and fills it without overlap; tests check that every preset fits and
/// stays readable.
/// </summary>
public static class LayoutPresets
{
    /// <summary>
    /// The readings the default layout adds where its conversion leaves room, each beside an overview card: Tctl, Board
    /// and VRM beside the CPU card, drive 1's beside GPU 1, drive 2's beside GPU 2. Only Extra small cells have room.
    /// </summary>
    public static readonly IReadOnlyList<(string Overview, string[] Readings)> DefaultExtraGroups =
    [
        ("overview.cpu", ["temp.tctl", "temp.board", "temp.vrm"]),
        ("overview.gpu1", ["drive1.used", "drive1.free", "drive1.read", "drive1.write"]),
        ("overview.gpu2", ["drive2.used", "drive2.free", "drive2.read", "drive2.write"]),
    ];

    /// <summary>Every reading of <see cref="DefaultExtraGroups"/>, in order.</summary>
    public static IReadOnlyList<string> DefaultExtras { get; } = DefaultExtraGroups.SelectMany(g => g.Readings).ToList();

    /// <summary>
    /// The default layout (Canvas ▸ Default layout) on <paramref name="size"/> cells: the standard header as a separator
    /// and the default cards, then <see cref="DefaultExtraGroups"/> where there is room (see <see cref="AddBeside"/>);
    /// the readings left out are reported.
    /// </summary>
    public static CardGrid Default(CellSize size, Action<string>? warn = null)
    {
        var grid = BarLayout.ToSeparators(CardGrid.Default, PanelBars.StandardHeader, BarLayout.AuthoredGrid(PanelBars.StandardHeader), size, warn);
        var left = new List<string>();
        foreach (var (overview, readings) in DefaultExtraGroups)
        {
            var next = AddBeside(grid, overview, readings);
            if (ReferenceEquals(next, grid)) left.AddRange(readings);
            grid = next;
        }
        if (left.Count > 0)
            warn?.Invoke($"Default layout: no room on {size.Label()} cells for {string.Join(", ", left)}; left out.");
        return grid;
    }

    /// <summary>
    /// <paramref name="readings"/> in a column beside overview card <paramref name="overview"/>. An overview wider than
    /// its head whose free cells are too thin for a reading placed in it is cut to the head's width (it draws the same:
    /// only the head is drawn there), and the readings share the freed columns' full height, top to bottom, the first
    /// ones taking the rows left over. Unchanged unless every reading fits.
    /// </summary>
    static CardGrid AddBeside(CardGrid grid, string overview, string[] readings)
    {
        int i = grid.Cards.ToList().FindIndex(c => c.Content == overview);
        if (i < 0 || grid.Cards[i] is not { HeadSize: { } head } card || head.W >= card.W || HasInnerRoom(grid, card)
            || readings.Length > card.H)
            return grid;
        var next = grid.Reframe(i, card.Col, card.Row, head.W, card.H);
        if (ReferenceEquals(next, grid)) return grid;
        int col = card.Col + head.W, w = card.W - head.W, row = card.Row;
        for (int k = 0; k < readings.Length; k++)
        {
            int h = card.H / readings.Length + (k < card.H % readings.Length ? 1 : 0);
            var reading = new GridCard(readings[k], col, row, w, h) { CellSize = grid.CellSize };
            if (!next.Fits(reading)) return grid;
            next = next with { Cards = [.. next.Cards, reading] };
            row += h;
        }
        return next;
    }

    /// <summary>True if some free cell of an overview card takes a placed reading of the smallest card.</summary>
    static bool HasInnerRoom(CardGrid grid, GridCard card)
    {
        var (w, h) = grid.MinCard;
        for (int row = 0; row < card.H; row++)
            for (int col = 0; col < card.W; col++)
                if (card.InnerFits(new GridCard("", col, row, w, h))) return true;
        return false;
    }

    static GridCard C(string id, int col, int row, int w, int h, params GridCard[] inner) =>
        new(id, col, row, w, h, Inner: inner.Length > 0 ? inner : null);

    /// <summary>One-line readings two to a row from (<paramref name="col"/>, <paramref name="row"/>) down: <paramref name="w1"/> then <paramref name="w2"/> columns wide.</summary>
    static IEnumerable<GridCard> Pairs(int col, int row, int w1, int w2, string[] ids) =>
        ids.Select((id, i) => i % 2 == 0 ? C(id, col, row + i / 2, w1, 1) : C(id, col + w1, row + i / 2, w2, 1));

    static PanelBars Header(params string?[] slots) => new(Header: true, HeaderSlots: slots);

    static readonly string?[] StandardHeader = ["sys.uptime", "net.down", "net.up", null, "sys.date", "sys.clock"];

    public static readonly IReadOnlyList<LayoutPreset> All =
    [
        new("gaming", "Gaming", "GPU 1 up front with its fans, the CPU card, GPU load gauge and the cooling fans.",
            new CardGrid(
            [
                C("overview.gpu1", 0, 0, 8, 5, C("gpu1.fan", 6, 0, 2, 2), C("fan.chassis3", 6, 2, 2, 2)),
                C("overview.cpu", 8, 0, 6, 4),
                C("ram.used", 8, 4, 3, 1), C("temp.tctl", 11, 4, 3, 1),
                C("gpu1.load", 14, 0, 4, 3),
                C("fan.aio", 14, 3, 4, 1), C("fan.cpu", 14, 4, 4, 1),
            ]),
            Header("sys.clock", "gpu1.fan", "fan.aio", "net.down", "net.up", "sys.uptime")),

        new("streaming", "Streaming", "CPU and GPU 1 for encoding, the network card with upload, and the recording drive.",
            new CardGrid(
            [
                C("overview.cpu", 0, 0, 6, 4), C("overview.gpu1", 6, 0, 6, 4),
                C("overview.network", 12, 0, 6, 2),
                C("drive2.write", 12, 2, 3, 3), C("drive2.used", 15, 2, 3, 3),
                C("fan.aio", 0, 4, 2, 1), C("fan.cpu", 2, 4, 2, 1), C("ram.used", 4, 4, 2, 1),
                C("gpu1.fan", 6, 4, 2, 1), C("fan.chassis3", 8, 4, 2, 1), C("drive1.write", 10, 4, 2, 1),
            ]),
            Header("sys.clock", "net.up", "net.down", null, "sys.uptime", "sys.date")),

        new("ai-server", "AI server", "Both GPUs (VRAM, power), the loaded LM Studio model, model-loading drive reads and GPU fans.",
            new CardGrid(
            [
                C("overview.gpu1", 0, 0, 6, 4), C("overview.gpu2", 6, 0, 6, 4),
                C("lmstudio.model", 12, 0, 6, 2),
                C("cpu.power", 12, 2, 3, 2), C("temp.cpu", 15, 2, 3, 2),
                C("gpu1.fan", 0, 4, 2, 1), C("gpu2.fan", 2, 4, 2, 1), C("fan.chassis3", 4, 4, 2, 1), C("fan.chassis5", 6, 4, 2, 1),
                C("drive1.read", 8, 4, 2, 1), C("drive2.read", 10, 4, 2, 1), C("temp.board", 12, 4, 3, 1), C("temp.vrm", 15, 4, 3, 1),
            ]),
            Header("sys.clock", "sys.uptime", "ram.used", "cpu.load", "net.down", "net.up")),

        new("rendering", "Rendering", "A big CPU card with Tctl, VRM and its fans, GPU 1, and the drives being written.",
            new CardGrid(
            [
                C("overview.cpu", 0, 0, 9, 5,
                    C("temp.tctl", 6, 0, 3, 2), C("temp.vrm", 6, 2, 3, 2),
                    C("fan.aio", 0, 4, 3, 1), C("fan.cpu", 3, 4, 3, 1), C("temp.board", 6, 4, 3, 1)),
                C("overview.gpu1", 9, 0, 6, 4),
                C("drive1.write", 15, 0, 3, 2), C("drive1.free", 15, 2, 3, 2),
                C("gpu1.fan", 9, 4, 3, 1), C("drive2.write", 12, 4, 3, 1), C("drive2.free", 15, 4, 3, 1),
            ]),
            Header(StandardHeader)),

        new("overclocking", "Overclocking", "The three overview cards, every temperature in the header, every power reading and limit in the footer.",
            new CardGrid([C("overview.cpu", 0, 0, 6, 4), C("overview.gpu1", 6, 0, 6, 4), C("overview.gpu2", 12, 0, 6, 4)], 18, 4),
            new PanelBars(Header: true, Footer: true,
                HeaderSlots: ["temp.cpu", "temp.tctl", "temp.vrm", "temp.board", "gpu1.temp", "gpu1.memtemp"],
                FooterSlots: ["cpu.power", "gpu1.power", "gpu2.power", "gpu1.limit", "gpu2.limit", "sys.clock"])),

        new("thermals", "Thermals", "Every fan and every temperature, with loads and power in a row: for cooling and noise tuning.",
            new CardGrid(
            [
                C("overview.fans", 0, 0, 8, 4),
                C("temp.cpu", 8, 0, 2, 2), C("temp.tctl", 10, 0, 2, 2), C("temp.vrm", 12, 0, 2, 2), C("temp.board", 14, 0, 2, 2), C("drive1.temp", 16, 0, 2, 2),
                C("gpu1.temp", 8, 2, 2, 2), C("gpu1.memtemp", 10, 2, 2, 2), C("gpu2.temp", 12, 2, 2, 2), C("gpu2.memtemp", 14, 2, 2, 2), C("drive2.temp", 16, 2, 2, 2),
                C("cpu.load", 0, 4, 3, 1), C("gpu1.load", 3, 4, 3, 1), C("gpu2.load", 6, 4, 3, 1),
                C("cpu.power", 9, 4, 3, 1), C("gpu1.power", 12, 4, 3, 1), C("gpu2.power", 15, 4, 3, 1),
            ]),
            Header(StandardHeader)),

        new("storage", "Storage", "The Storage card, both drives' usage gauges and temperatures, and the network: for a NAS or file transfers.",
            new CardGrid(
            [
                C("overview.storage", 0, 0, 8, 4),
                C("drive1.used", 8, 0, 4, 3), C("drive2.used", 12, 0, 4, 3),
                C("drive1.temp", 16, 0, 2, 2), C("drive2.temp", 16, 2, 2, 1),
                C("overview.network", 8, 3, 4, 2), C("ram.used", 12, 3, 3, 2), C("sys.uptime", 15, 3, 3, 2),
                C("cpu.load", 0, 4, 4, 1), C("fan.chassis3", 4, 4, 4, 1),
            ]),
            Header(StandardHeader)),

        new("downloads", "Downloads", "Big download and upload speeds, with the drives being written and their free space.",
            new CardGrid(
            [
                C("net.down", 0, 0, 9, 3), C("net.up", 9, 0, 9, 3),
                C("drive1.write", 0, 3, 4, 2), C("drive2.write", 4, 3, 4, 2), C("drive1.free", 8, 3, 4, 2), C("drive2.free", 12, 3, 4, 2),
                C("drive1.temp", 16, 3, 2, 2),
            ]),
            Header("sys.clock", "sys.date", "sys.uptime", null, "cpu.load", "ram.used")),

        new("desk-clock", "Desk clock", "A big clock with the date and uptime, plus CPU / GPU load and temperature: a glance from across the room.",
            new CardGrid(
            [
                C("sys.clock", 0, 0, 10, 3), C("sys.date", 10, 0, 8, 2), C("sys.uptime", 10, 2, 8, 1),
                C("cpu.load", 0, 3, 4, 2), C("gpu1.load", 4, 3, 4, 2), C("temp.cpu", 8, 3, 3, 2), C("gpu1.temp", 11, 3, 3, 2), C("ram.used", 14, 3, 4, 2),
            ]),
            PanelBars.None),

        new("dashboard", "Dashboard", "Everything at once: the three overview cards, the standard header, fans and drive temperatures in a footer.",
            new CardGrid([C("overview.cpu", 0, 0, 6, 4), C("overview.gpu1", 6, 0, 6, 4), C("overview.gpu2", 12, 0, 6, 4)], 18, 4),
            new PanelBars(Header: true, Footer: true, HeaderSlots: StandardHeader,
                FooterSlots: ["fan.aio", "fan.cpu", "fan.chassis3", "fan.chassis5", "drive1.temp", "drive2.temp"])),

        // from the user's own "Local AI completed" layout, written on Extra small cells (30 × 9) with lines between the
        // cards, every cell used: a header and a footer strip, the overview cards as wide as their head (no 2-column strip
        // too narrow for a reading), memory temperatures and RAM in a column on the right
        LayoutPreset.FromGrid("local-ai", "Local AI",
            "Clock, date, uptime and network on top; the drives; the CPU card with the loaded LM Studio model; both GPUs with VRAM; GPU memory temperatures and RAM; temperatures and fans at the bottom.",
            new CardGrid(
            [
                C(Separators.Horizontal, 0, 0, 30, 1,
                    C("sys.clock", 0, 0, 6, 1), C("sys.date", 6, 0, 6, 1), C("sys.uptime", 12, 0, 6, 1), C("net.down", 18, 0, 6, 1), C("net.up", 24, 0, 6, 1)),
                new GridCard("overview.drives", 0, 1, 3, 7, Head:
                [                                                                       // one reading per cell, 3 a row
                    // drives (model loading: reads), then what an AI workload pushes: loads, temperatures, power limits, power
                    "drive1.used", "drive1.free", "drive1.temp",  "drive1.read", "drive1.write", "temp.board",
                    "drive2.used", "drive2.free", "drive2.temp",  "drive2.read", "drive2.write", "cpu.load",
                    "gpu1.load", "gpu2.load", "gpu1.temp",        "gpu1.limit", "gpu2.limit", "gpu2.temp",
                    "cpu.power", "gpu1.power", "gpu2.power",
                ]),
                C("overview.cpu", 3, 1, 7, 7, C("lmstudio.model", 0, 5, 7, 2)),
                C("overview.gpu1", 10, 1, 7, 7, C("gpu1.vram", 0, 5, 7, 2)),
                C("overview.gpu2", 17, 1, 7, 7, C("gpu2.vram", 0, 5, 7, 2)),
                C("gpu1.memtemp", 24, 1, 6, 2), C("gpu2.memtemp", 24, 3, 6, 2), C("ram.used", 24, 5, 6, 3),
                C(Separators.Horizontal, 0, 8, 30, 1,
                    C("temp.tctl", 0, 0, 5, 1), C("temp.vrm", 5, 0, 5, 1), C("fan.aio", 10, 0, 5, 1),
                    C("fan.cpu", 15, 0, 5, 1), C("gpu1.fan", 20, 0, 5, 1), C("gpu2.fan", 25, 0, 5, 1)),
            ], CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Columns, CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Rows, CellSize.ExtraSmall,
            [
                new GridLine(false, 3, 1, 7), new GridLine(false, 10, 1, 7), new GridLine(false, 17, 1, 7), new GridLine(false, 24, 1, 7),
            ])),

        // every reading of the catalogue but the 16 per-core loads (too many to read beside the rest), once each, on
        // Extra small cells (30 × 9) with every cell used: the CPU card with Tctl, Board, VRM and its clock under its
        // gauge; both GPU gauges with their other readings and the fans under them; the clock, LM Studio, network, CCDs
        // and a column per drive on the right
        LayoutPreset.FromGrid("full-stats", "Full stats",
            "Every reading at once but the per-core loads: the CPU, GPU, fan, drive, network, clock and LM Studio readings, on Extra small cells.",
            new CardGrid(
            [
                C("overview.cpu", 0, 0, 8, 9,
                    C("temp.tctl", 0, 5, 4, 2), C("temp.board", 4, 5, 4, 2), C("temp.vrm", 0, 7, 4, 2), C("cpu.clock", 4, 7, 4, 2)),
                C("overview.gpu1", 8, 0, 7, 5), C("overview.gpu2", 15, 0, 7, 5),
                .. Pairs(8, 5, 3, 4, ["gpu1.memtemp", "gpu1.clock", "gpu1.limit", "gpu1.vram", "gpu1.fan", "fan.chassis3", "fan.aio", "fan.cpu"]),
                .. Pairs(15, 5, 3, 4, ["gpu2.memtemp", "gpu2.clock", "gpu2.limit", "gpu2.vram", "gpu2.fan", "fan.chassis5", "fan.cpuopt", "ram.used"]),
                .. Pairs(22, 0, 4, 4, ["sys.clock", "sys.date", "sys.uptime", "lmstudio.model", "net.down", "net.up", "temp.ccd1", "temp.ccd2",
                    "drive1.used", "drive2.used", "drive1.free", "drive2.free", "drive1.temp", "drive2.temp",
                    "drive1.read", "drive2.read", "drive1.write", "drive2.write"]),
            ], CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Columns, CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Rows, CellSize.ExtraSmall)),

        // from the user's own "frank ai" layout, on Extra small cells (30 × 9) with lines between the columns, every cell
        // used: a top strip (time, LM Studio, network); the drives on the left; a column each for the CPU, GPU 1 and GPU 2
        // with load and memory rings (maximum and total shown) and their power, temperatures, clocks and fans under them;
        // board temperatures and case fans in a bottom strip
        LayoutPreset.FromGrid("workstation", "Workstation",
            "Load and memory rings for the CPU and both GPUs with their power, temperatures, clocks and fans; the drives; time, LM Studio and network on top; board temperatures and case fans at the bottom.",
            new CardGrid(
            [
                C("sys.clock", 0, 0, 5, 1), C("sys.date", 5, 0, 5, 1), C("sys.uptime", 10, 0, 5, 1), C("lmstudio.model", 15, 0, 7, 1),
                C("net.down", 22, 0, 4, 1), C("net.up", 26, 0, 4, 1),
                C("drive1.read", 0, 1, 6, 1), C("drive1.write", 0, 2, 6, 1), C("drive1.temp", 0, 3, 6, 1),
                C("drive2.read", 0, 4, 6, 1), C("drive2.write", 0, 5, 6, 1), C("drive2.temp", 0, 6, 6, 1), C("temp.board", 0, 7, 6, 1),
                .. RingColumn(6, "cpu.load", "ram.used", ["cpu.power", "temp.cpu", "temp.tctl", "cpu.clock", "fan.aio", "fan.cpu"]),
                .. RingColumn(14, "gpu1.load", "gpu1.vram", ["gpu1.power", "gpu1.temp", "gpu1.clock", "gpu1.memtemp", "gpu1.fan", "gpu1.limit"]),
                .. RingColumn(22, "gpu2.load", "gpu2.vram", ["gpu2.power", "gpu2.temp", "gpu2.clock", "gpu2.memtemp", "gpu2.fan", "gpu2.limit"]),
                C("temp.vrm", 0, 8, 5, 1), C("temp.ccd1", 5, 8, 5, 1), C("temp.ccd2", 10, 8, 5, 1),
                C("fan.cpuopt", 15, 8, 5, 1), C("fan.chassis3", 20, 8, 5, 1), C("fan.chassis5", 25, 8, 5, 1),
            ], CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Columns, CanvasGeometry.For(CellSize.ExtraSmall, null).Grid.Rows, CellSize.ExtraSmall,
            [
                new GridLine(true, 1, 0, 30), new GridLine(true, 8, 0, 30),
                new GridLine(false, 6, 1, 7), new GridLine(false, 14, 1, 7), new GridLine(false, 22, 1, 7),
            ])),
    ];

    /// <summary>
    /// A column 8 cells wide from <paramref name="col"/>, rows 1–7: a load ring (maximum shown) and a memory ring (total
    /// shown), 4×4 each, then <paramref name="lines"/> two to a row, 4×1 each (maximum shown but on clocks and power limits).
    /// </summary>
    static IEnumerable<GridCard> RingColumn(int col, string load, string memory, string[] lines)
    {
        yield return C(load, col, 1, 4, 4) with { Gauge = GaugeShape.Ring, ShowMax = true };
        yield return C(memory, col + 4, 1, 4, 4) with { Gauge = GaugeShape.Ring, ShowTotal = true };
        for (int k = 0; k < lines.Length; k++)
            yield return C(lines[k], col + k % 2 * 4, 5 + k / 2, 4, 1) with { ShowMax = !lines[k].EndsWith(".clock") && !lines[k].EndsWith(".limit") };
    }
}
