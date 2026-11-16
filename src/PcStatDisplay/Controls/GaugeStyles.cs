using PcStatDisplay.Layout;

namespace PcStatDisplay.Controls;

/// <summary>
/// The gauge shape of the card being built (<see cref="GridCard.Gauge"/>): a card sets it while it is built
/// (<see cref="Use"/>), and every <see cref="RingGauge"/> made inside it, readings placed in it included, takes it.
/// <see cref="Draws"/> tells whether a card draws a gauge at all (for its Gauge style menu).
/// </summary>
public static class GaugeStyles
{
    [ThreadStatic] static GaugeShape? _current;
    [ThreadStatic] static bool _drawn;

    /// <summary>The shape for a gauge made now; records that a gauge was drawn.</summary>
    public static GaugeShape Take()
    {
        _drawn = true;
        return _current ?? GaugeShape.Ring;
    }

    /// <summary>The shape the card being built chose; null: its default (rings for gauges, a bar under a tile's value).</summary>
    public static GaugeShape? Chosen => _current;

    /// <summary>Applies <paramref name="shape"/> until the result is disposed; null keeps the enclosing card's (a reading placed in a card follows the card).</summary>
    public static IDisposable Use(GaugeShape? shape)
    {
        if (shape is not { } s) return new Scope(() => { });
        var before = _current;
        _current = s;
        return new Scope(() => _current = before);
    }

    /// <summary>True if <paramref name="build"/> makes at least one gauge.</summary>
    public static bool Draws(Action build)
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
