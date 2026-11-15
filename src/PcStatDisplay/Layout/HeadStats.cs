namespace PcStatDisplay.Layout;

/// <summary>
/// The stats in the head of a CPU / GPU overview card, each a placeholder whose reading can be chosen (Canvas or a
/// click while unlocked). CPU: 0 temperature, 1 power, 2 RAM. GPU: 0 temperature, 1 memory temperature, 2 power,
/// 3 power limit, 4 VRAM. The gauge variant shows stats 0 and 1 (CPU) or 0 and 2 (GPU). A stat can also be emptied
/// (<see cref="Cleared"/>).
/// </summary>
public static class HeadStats
{
    static string[] Defaults(string? content) => content switch
    {
        "overview.cpu" => ["temp.cpu", "cpu.power", "ram.used"],
        "overview.gpu1" => ["gpu1.temp", "gpu1.memtemp", "gpu1.power", "gpu1.limit", "gpu1.vram"],
        "overview.gpu2" => ["gpu2.temp", "gpu2.memtemp", "gpu2.power", "gpu2.limit", "gpu2.vram"],
        "overview.drives" => [
            "drive1.used", "drive1.free", "drive1.temp",
            "drive1.read", "drive1.write", Cleared,
            "drive2.used", "drive2.free", "drive2.temp",
            "drive2.read", "drive2.write", Cleared,
            Cleared, Cleared, Cleared,
            Cleared, Cleared, Cleared,
            Cleared, Cleared, Cleared,
        ],
        _ => [],
    };

    /// <summary>The value stored for a head stat the user emptied (nothing shown there).</summary>
    public const string Cleared = "";

    /// <summary>How many head stats a content has (0 for anything but an overview).</summary>
    public static int Count(string? content) => Defaults(content).Length;

    /// <summary>The reading head stat <paramref name="index"/> shows by default, or null.</summary>
    public static string? Default(string? content, int index) =>
        Defaults(content) is var d && index >= 0 && index < d.Length ? d[index] : null;
}
