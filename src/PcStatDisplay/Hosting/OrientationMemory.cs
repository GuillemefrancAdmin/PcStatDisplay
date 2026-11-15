namespace PcStatDisplay.Hosting;

/// <summary>A connected monitor as seen now: hardware path, GDI name and DMDO_* orientation (0–3).</summary>
public readonly record struct MonitorOrientation(string MonitorPath, string Device, int Orientation);

/// <summary>What to do at start: orientations to put back, and remembered monitors that aren't connected.</summary>
public sealed record OrientationPlan(IReadOnlyList<(SavedOrientation Saved, MonitorOrientation Now)> Apply,
    IReadOnlyList<SavedOrientation> Missing);

/// <summary>
/// The orientations remembered per monitor (<see cref="PanelSettings.Orientations"/>), matched by hardware path only:
/// Windows can renumber <c>\\.\DISPLAYn</c> after a reboot, and turning whatever monitor now has the old number could
/// turn the wrong screen.
/// </summary>
public static class OrientationMemory
{
    public static OrientationPlan Plan(IReadOnlyList<SavedOrientation>? saved, IReadOnlyList<MonitorOrientation> current)
    {
        var apply = new List<(SavedOrientation, MonitorOrientation)>();
        var missing = new List<SavedOrientation>();
        foreach (var s in saved ?? [])
        {
            var now = current.FirstOrDefault(c => Same(c.MonitorPath, s.MonitorPath));
            if (now == default) missing.Add(s);
            else if (now.Orientation != s.Orientation) apply.Add((s, now));
        }
        return new OrientationPlan(apply, missing);
    }

    /// <summary>The list with this monitor's orientation added, or replacing its earlier entry.</summary>
    public static IReadOnlyList<SavedOrientation> Record(IReadOnlyList<SavedOrientation>? saved, MonitorOrientation now) =>
        [.. (saved ?? []).Where(s => !Same(s.MonitorPath, now.MonitorPath)), new SavedOrientation(now.MonitorPath, now.Device, now.Orientation)];

    /// <summary>The saved entry for a monitor, if any.</summary>
    public static SavedOrientation? Find(IReadOnlyList<SavedOrientation>? saved, string monitorPath) =>
        saved?.FirstOrDefault(s => Same(s.MonitorPath, monitorPath));

    static bool Same(string a, string b) => a.Length > 0 && string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
