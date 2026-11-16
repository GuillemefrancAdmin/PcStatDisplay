using PcStatDisplay.Layout;

namespace PcStatDisplay.Controls;

/// <summary>
/// The labels drawn on a card ("CPU TEMP", "POWER", "LOAD", the title, a reading's name…), renamed as the user chose
/// (<see cref="GridCard.Labels"/>: default text → shown text). A card sets its renames while it is built
/// (<see cref="Use"/>); everything drawn inside it, readings placed in it included, asks <see cref="L"/> or
/// <see cref="Def"/>. <see cref="Collect"/> lists the labels a card draws, for the Rename labels dialog.
/// </summary>
public static class CardLabels
{
    [ThreadStatic] static IReadOnlyDictionary<string, string>? _renames;
    [ThreadStatic] static List<string>? _seen;

    /// <summary>The label to draw for <paramref name="text"/>: its rename on this card, else itself. Recorded when collecting.</summary>
    public static string L(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return text;
        if (_seen is { } seen && !seen.Contains(text)) seen.Add(text);
        return _renames is { } r && r.TryGetValue(text, out var shown) && !string.IsNullOrWhiteSpace(shown) ? shown : text;
    }

    /// <summary>A reading with its name renamed for this card (and memory with its total, if the card shows totals).</summary>
    public static SensorDef Def(SensorDef def)
    {
        def = MemoryTotals.Apply(ReadingMaxes.Apply(def));   // maxes first: they skip memory, which shows its total instead
        return L(def.Name) is var name && name != def.Name ? def with { Name = name } : def;
    }

    /// <summary>Applies <paramref name="renames"/> to what is built until the result is disposed; null keeps the enclosing card's (a reading placed in a card follows the card).</summary>
    public static IDisposable Use(IReadOnlyDictionary<string, string>? renames)
    {
        if (renames is null) return Scope.None;
        var before = _renames;
        _renames = renames;
        return new Scope(() => _renames = before);
    }

    /// <summary>The labels drawn while <paramref name="build"/> runs, in order, without renames.</summary>
    public static IReadOnlyList<string> Collect(Action build)
    {
        var (seenBefore, renamesBefore) = (_seen, _renames);
        _seen = [];
        _renames = null;
        try
        {
            build();
            return _seen;
        }
        finally { (_seen, _renames) = (seenBefore, renamesBefore); }
    }

    sealed class Scope(Action end) : IDisposable
    {
        public static readonly IDisposable None = new Scope(() => { });
        public void Dispose() => end();
    }
}
