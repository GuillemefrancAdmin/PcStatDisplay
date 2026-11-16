using PcStatDisplay.Layout;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Controls;

/// <summary>
/// Whether the card being built shows its readings against their maximum (<see cref="GridCard.ShowMax"/>, with the
/// card's own <see cref="GridCard.Max"/>): a card sets it while it is built (<see cref="Use"/>), and every number
/// reading drawn inside it, readings placed in it included, reads "62 / 95°C". Memory has its own total
/// (<see cref="MemoryTotals"/>). <see cref="Shows"/> tells whether a card draws a reading that can.
/// </summary>
public static class ReadingMaxes
{
    [ThreadStatic] static bool _on;
    [ThreadStatic] static double? _override;
    [ThreadStatic] static bool _drawn;

    /// <summary><paramref name="def"/> as the card shows it: with its maximum when the card chose it and one is known; records a number reading.</summary>
    public static SensorDef Apply(SensorDef def)
    {
        if (def.IsText || MemoryTotals.IsMemory(def)) return def;
        _drawn = true;
        return _on && (_override ?? def.DefaultMax) is { } max ? def with { ShownMax = max } : def;
    }

    /// <summary>The unit drawn after the value: " / 95°C" when the reading shows its maximum, else <paramref name="shownUnit"/>.</summary>
    public static string Unit(SensorDef def, string shownUnit) => Forms(def, shownUnit)[0];

    /// <summary>The ways to draw the maximum, widest first: " / 2500 rpm", "/2500 rpm", "/2500"; then <paramref name="shownUnit"/>
    /// alone (no maximum). Just <paramref name="shownUnit"/> when the reading doesn't show its maximum.</summary>
    public static string[] Forms(SensorDef def, string shownUnit)
    {
        if (def.ShownMax is not { } max || Units.Shown(max, def.Unit).Value is not { } m) return [shownUnit];
        string n = Format.Number(m, 0);
        return [$" / {n}{shownUnit}", $"/{n}{shownUnit.Trim()}", $"/{n}", shownUnit];
    }

    /// <summary>Applies <paramref name="card"/>'s choice until disposed: its own maximum always (a reading placed in a card
    /// doesn't take the card's), Show maximum when on (off keeps the enclosing card's).</summary>
    public static IDisposable Use(GridCard card)
    {
        var (on, over) = (_on, _override);
        _on = on || card.ShowMax;
        _override = card.Max;
        return new Scope(() => (_on, _override) = (on, over));
    }

    /// <summary>True if <paramref name="build"/> draws at least one number reading (not memory).</summary>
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
