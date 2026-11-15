namespace PcStatDisplay.Layout;

/// <summary>
/// A ready-made layout for one use, written as the former bars (with their readings) and cards on the grid those bars
/// left (<see cref="BarLayout.AuthoredGrid"/>). <see cref="On"/> gives it as cards and separators on today's grid.
/// </summary>
public sealed record LayoutPreset(string Id, string Name, string Tooltip, CardGrid Grid, PanelBars Bars)
{
    /// <summary>The preset on <paramref name="size"/> cells: each bar a separator at its place, the cards converted past them.</summary>
    public CardGrid On(CellSize size, Action<string>? warn = null) =>
        BarLayout.ToSeparators(Grid, Bars, BarLayout.AuthoredGrid(Bars), size, warn);
}

/// <summary>
/// The layouts offered in Canvas ▸ Layout presets. Each grid is sized for its bars (18 × 5 under a header bar, 18 × 4
/// with a header and a footer, 18 × 5 with no bars) and fills it without overlap; tests check that every preset fits and
/// stays readable.
/// </summary>
public static class LayoutPresets
{
    /// <summary>The default layout (Canvas ▸ Default layout) on <paramref name="size"/> cells: the standard header as a separator and the default cards.</summary>
    public static CardGrid Default(CellSize size, Action<string>? warn = null) =>
        BarLayout.ToSeparators(CardGrid.Default, PanelBars.StandardHeader, BarLayout.AuthoredGrid(PanelBars.StandardHeader), size, warn);

    static GridCard C(string id, int col, int row, int w, int h, params GridCard[] inner) =>
        new(id, col, row, w, h, Inner: inner.Length > 0 ? inner : null);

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
    ];
}
