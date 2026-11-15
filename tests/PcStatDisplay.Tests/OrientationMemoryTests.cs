using System.IO;
using PcStatDisplay.Hosting;

namespace PcStatDisplay.Tests;

public class OrientationMemoryTests
{
    const string Bar = @"\\?\DISPLAY#AAA0001#5&1&0&UID4353#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";
    const string Main = @"\\?\DISPLAY#BBB0002#5&1&0&UID4354#{e6f07b5f-ee97-4a90-b076-33f57bf4eaa7}";

    [Fact]
    public void Lost_orientation_is_put_back_and_kept_one_is_left_alone()
    {
        var saved = new[] { new SavedOrientation(Bar, @"\\.\DISPLAY2", 3), new SavedOrientation(Main, @"\\.\DISPLAY1", 0) };
        var plan = OrientationMemory.Plan(saved, [new(Bar, @"\\.\DISPLAY2", 0), new(Main, @"\\.\DISPLAY1", 0)]);
        var (s, now) = Assert.Single(plan.Apply);
        Assert.Equal((3, @"\\.\DISPLAY2"), (s.Orientation, now.Device));
        Assert.Empty(plan.Missing);
    }

    [Fact]
    public void Matching_is_by_hardware_path_not_display_number()
    {
        var saved = new[] { new SavedOrientation(Bar, @"\\.\DISPLAY2", 3) };

        // Renumbered: the bar screen is now DISPLAY5, and the main screen took DISPLAY2.
        var plan = OrientationMemory.Plan(saved, [new(Main, @"\\.\DISPLAY2", 0), new(Bar, @"\\.\DISPLAY5", 0)]);
        Assert.Equal(@"\\.\DISPLAY5", Assert.Single(plan.Apply).Now.Device);

        // Bar screen gone: DISPLAY2 (another monitor) is not touched, and the entry is reported missing.
        plan = OrientationMemory.Plan(saved, [new(Main, @"\\.\DISPLAY2", 0)]);
        Assert.Empty(plan.Apply);
        Assert.Equal(Bar, Assert.Single(plan.Missing).MonitorPath);
    }

    [Fact]
    public void Monitor_without_a_path_never_matches()
    {
        var saved = new[] { new SavedOrientation("", @"\\.\DISPLAY2", 3) };
        var plan = OrientationMemory.Plan(saved, [new("", @"\\.\DISPLAY2", 0)]);
        Assert.Empty(plan.Apply);
        Assert.Null(OrientationMemory.Find(saved, ""));
    }

    [Fact]
    public void Nothing_saved_plans_nothing() =>
        Assert.Equal((0, 0), (OrientationMemory.Plan(null, [new(Bar, "x", 1)]).Apply.Count, OrientationMemory.Plan(null, []).Missing.Count));

    [Fact]
    public void Record_adds_or_replaces_one_entry()
    {
        var one = OrientationMemory.Record(null, new(Bar, @"\\.\DISPLAY2", 1));
        var two = OrientationMemory.Record(one, new(Main, @"\\.\DISPLAY1", 0));
        var replaced = OrientationMemory.Record(two, new(Bar.ToUpperInvariant(), @"\\.\DISPLAY5", 3));
        Assert.Equal(2, replaced.Count);
        Assert.Equal(3, OrientationMemory.Find(replaced, Bar)!.Orientation);
        Assert.Equal(@"\\.\DISPLAY5", OrientationMemory.Find(replaced, Bar)!.Device);
        Assert.Equal(0, OrientationMemory.Find(replaced, Main)!.Orientation);
    }
}

public sealed class SavedOrientationSettingsTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "panel-settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Orientations_round_trip()
    {
        var entries = new[] { new SavedOrientation(@"\\?\DISPLAY#AAA0001#x", @"\\.\DISPLAY2", 3) };
        new PanelSettings(Locked: true, Orientations: entries).Save(FilePath);
        var loaded = PanelSettings.Load(FilePath);
        Assert.Equal(entries, loaded.Orientations);
        Assert.True(loaded.Locked);
    }

    [Fact]
    public void Older_file_without_orientations_loads_the_rest()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """{ "locked": true, "monitor": null, "position": { "x": 5, "y": 6 } }""");
        var loaded = PanelSettings.Load(FilePath);
        Assert.Null(loaded.Orientations);
        Assert.True(loaded.Locked);
        Assert.Equal(new SavedPoint(5, 6), loaded.Position);
    }
}
