using PcStatDisplay.Layout;

namespace PcStatDisplay.Controls;

/// <summary>
/// Whether the card being built shows its memory readings with their total (<see cref="GridCard.ShowTotal"/>): a card
/// sets it while it is built (<see cref="Use"/>), and every RAM / VRAM reading drawn inside it, readings placed in it
/// included, reads "11.6 / 64 GB" instead of "11924 MB". <see cref="Shows"/> tells whether a card draws one at all.
/// </summary>
public static class MemoryTotals
{
    [ThreadStatic] static bool _on;
    [ThreadStatic] static bool _drawn;

    /// <summary>True for a reading in MB with a large range: RAM and VRAM.</summary>
    public static bool IsMemory(SensorDef def) => def.Unit.Trim() == "MB" && (def.Bar?.Max ?? 0) >= 10000;

    /// <summary>True while the card being built shows totals.</summary>
    public static bool On => _on;

    /// <summary><paramref name="def"/> as the card shows it: a memory reading with its total when the card chose it; records that a memory reading was drawn.</summary>
    public static SensorDef Apply(SensorDef def)
    {
        if (!IsMemory(def) || def.Value is not { } mb) return def;
        _drawn = true;
        if (!_on) return def;
        var bar = def.Bar!;   // the bar in GB too, like the value
        return def with
        {
            Unit = $" / {Total(def)} GB", Value = s => mb(s) / 1024, Decimals = 1,
            Bar = new BarSpec(bar.Max / 1024, bar.L1 / 1024, bar.L2 / 1024, bar.L3 / 1024),
        };
    }

    /// <summary>The reading's total in GB ("64").</summary>
    public static string Total(SensorDef def) => $"{def.Bar!.Max / 1024:0.#}";

    /// <summary>Applies <paramref name="show"/> until the result is disposed; false keeps the enclosing card's (a reading placed in a card follows the card).</summary>
    public static IDisposable Use(bool show)
    {
        if (!show) return new Scope(() => { });
        var before = _on;
        _on = true;
        return new Scope(() => _on = before);
    }

    /// <summary>True if <paramref name="build"/> draws at least one memory reading.</summary>
    public static bool Shows(Action build)
    {
        var before = _drawn;
        _drawn = false;
        try
        {
            build();
            return _drawn;
        }
        finally { _drawn = before; }
    }

    sealed class Scope(Action end) : IDisposable
    {
        public void Dispose() => end();
    }
}
