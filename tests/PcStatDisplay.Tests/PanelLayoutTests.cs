using System.IO;
using PcStatDisplay.Hosting;
using PcStatDisplay.Layout;
using PcStatDisplay.Services;
using static PcStatDisplay.Hosting.MonitorPlacement;

namespace PcStatDisplay.Tests;

public class MonitorLabelTests
{
    static readonly MonitorRect Main = new(0, 0, 2560, 1440, true, @"\\.\DISPLAY1");
    static readonly MonitorRect Small = new(2560, 0, 1280, 400, false, @"\\.\DISPLAY2");
    static readonly MonitorRect Left = new(-1920, 200, 1920, 1080, false, @"\\.\DISPLAY3");

    [Fact]
    public void Numbers_left_to_right_then_top_to_bottom()
    {
        var below = new MonitorRect(0, 1440, 1920, 1080, false, @"\\.\DISPLAY4");
        var numbered = Numbered([Small, below, Main, Left]);
        Assert.Equal([Left, Main, below, Small], numbered.Select(n => n.Monitor));
        Assert.Equal([1, 2, 3, 4], numbered.Select(n => n.Number));
    }

    [Fact]
    public void Labels_show_size_and_position_or_primary()
    {
        Assert.Equal("2: 1280×400 at (2560, 0)", Label(2, Small));
        Assert.Equal("1: 2560×1440 (primary)", Label(1, Main));
        Assert.Equal("3: 1920×1080 at (-1920, 200)", Label(3, Left));
    }

    [Fact]
    public void Identify_text_shows_number_name_and_resolution()
    {
        Assert.Equal("2 · DELL U2720Q · 2560×1440", IdentifyText(2, Main, " DELL U2720Q "));
        Assert.Equal("DELL U2720Q · 2560×1440", IdentifyDetail(Main, "DELL U2720Q"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Identify_falls_back_to_device_name(string? name)
    {
        Assert.Equal("DISPLAY3", DisplayName(Left, name));
        Assert.Equal("3 · DISPLAY3 · 1920×1080", IdentifyText(3, Left, name));
    }

    [Fact]
    public void Identify_numbers_match_the_move_menu()
    {
        var numbered = Numbered([Small, Main, Left]);
        Assert.All(numbered, n => Assert.StartsWith($"{n.Number}: ", Label(n.Number, n.Monitor)));
        Assert.All(numbered, n => Assert.StartsWith($"{n.Number} · ", IdentifyText(n.Number, n.Monitor, null)));
    }

    [Fact]
    public void Identify_label_is_centred_and_fits_the_monitor()
    {
        Assert.Equal((2560 + 360, 80, 560, 240), IdentifyBounds(Small));     // 60 % of 400 = 240: fills 60 % of the height
        Assert.Equal((1000, 600, 560, 240), IdentifyBounds(Main));
        var tiny = new MonitorRect(0, 0, 800, 300, false);
        Assert.Equal((160, 60, 480, 180), IdentifyBounds(tiny));
    }

    [Fact]
    public void Friendly_names_on_this_pc_belong_to_connected_monitors()
    {
        var devices = Monitors().Select(m => m.Device).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var names = FriendlyNames();
        Assert.All(names, n =>
        {
            Assert.Contains(n.Key, devices);
            Assert.False(string.IsNullOrWhiteSpace(n.Value));
        });
        foreach (var n in names) Console.WriteLine($"{n.Key} = {n.Value}");
    }

    [Fact]
    public void Monitors_on_this_pc_have_device_names()
    {
        var monitors = Monitors();
        Assert.NotEmpty(monitors);
        Assert.All(monitors, m => Assert.StartsWith(@"\\.\DISPLAY", m.Device));
        Assert.Single(monitors, m => m.Primary);
    }
}

public sealed class PanelSettingsTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(_dir, "panel-settings.json");

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Round_trips()
    {
        var settings = new PanelSettings(true, new SavedMonitor(@"\\.\DISPLAY2", 2560, 0, 1280, 400), new SavedPoint(-10, 25));
        settings.Save(FilePath);
        Assert.Equal(settings, PanelSettings.Load(FilePath));
        Assert.False(File.Exists(FilePath + ".tmp"));
        Assert.Contains("\"locked\": true", File.ReadAllText(FilePath));

        var turned = settings with { PortraitTurnLeft = true };
        turned.Save(FilePath);
        Assert.Equal(turned, PanelSettings.Load(FilePath));
    }

    [Fact]
    public void Older_file_without_the_turn_direction_loads_the_rest()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, """
            { "locked": true, "monitor": { "device": "\\\\.\\DISPLAY2", "x": 2560, "y": 0, "width": 1280, "height": 400 }, "position": null }
            """);
        var loaded = PanelSettings.Load(FilePath);
        Assert.False(loaded.PortraitTurnLeft);
        Assert.True(loaded.Locked);
        Assert.Equal(@"\\.\DISPLAY2", loaded.Monitor?.Device);
    }

    [Fact]
    public void Missing_file_gives_defaults_without_logging()
    {
        Assert.Equal(PanelSettings.Default, PanelSettings.Load(FilePath));
        Assert.DoesNotContain(Log.Recent.ToArray(), l => l.Contains(_dir));
    }

    static readonly GridCard Zone = new(CardCatalog.ZoneId, 4, 1, 4, 2,
        Inner: [new("gpu1.load", 0, 0, 2, 2) { Gauge = GaugeShape.Bar, ShowMax = true }, new("gpu1.fan", 2, 0, 2, 1) { Plain = true }])
        { Name = "GPU 1 cooling" };

    static string Json(object? o) => System.Text.Json.JsonSerializer.Serialize(o);

    [Fact]
    public void Custom_overviews_round_trip_and_old_files_have_none()
    {
        var saved = new DateTime(2026, 12, 6, 21, 0, 0, DateTimeKind.Utc);
        var settings = PanelSettings.Default.WithOverview(SavedOverview.From(Zone, CellSize.Medium, "GPU 1 cooling", saved))!;
        settings.Save(FilePath);
        var loaded = PanelSettings.Load(FilePath);
        var o = Assert.Single(loaded.Overviews!);
        Assert.Equal(("GPU 1 cooling", "medium", 4, 2, saved), (o.Name, o.CellSize, o.W, o.H, o.Saved));
        Assert.Equal(Json(Zone.Inner), Json(o.Cards));
        Assert.Equal(Json(Zone with { Col = 0, Row = 0 }), Json(o.ToCard()));

        // a file without the field (every earlier version), and one written without overviews, load with none
        new PanelSettings(Locked: true).Save(FilePath);
        Assert.DoesNotContain("overviews", File.ReadAllText(FilePath));
        Assert.Null(PanelSettings.Load(FilePath).Overviews);
        Assert.Null(PanelSettings.Default.Overviews);   // Reset panel writes the defaults: no custom overview
    }

    [Fact]
    public void Custom_overview_names_are_trimmed_unique_and_not_empty()
    {
        var now = DateTime.UtcNow;
        var s = PanelSettings.Default;
        Assert.Equal("Overview 1", s.NextOverviewName());
        s = s.WithOverview(SavedOverview.From(Zone, CellSize.Medium, "  Overview 1 ", now))!;
        Assert.Equal("Overview 1", s.Overviews![0].Name);
        Assert.Equal("Overview 2", s.NextOverviewName());
        Assert.Null(s.WithOverview(SavedOverview.From(Zone, CellSize.Medium, "overview 1", now)));   // case ignored
        Assert.Null(s.WithOverview(SavedOverview.From(Zone, CellSize.Medium, "  ", now)));
        Assert.NotNull(s.OverviewNameError(""));

        s = s.WithOverview(SavedOverview.From(Zone, CellSize.Medium, "Overview 3", now))!;
        Assert.Equal("Overview 2", s.NextOverviewName());                                          // the first free number
        Assert.Null(s.RenameOverview("Overview 1", "Overview 3"));
        Assert.Null(s.RenameOverview("Nope", "X"));
        var renamed = s.RenameOverview("Overview 1", " Thermals strip ")!;
        Assert.Equal(["Thermals strip", "Overview 3"], renamed.Overviews!.Select(o => o.Name));
        Assert.NotNull(s.RenameOverview("Overview 1", "OVERVIEW 1"));                               // its own name, new case

        var deleted = renamed.DeleteOverview("thermals strip");
        Assert.Equal(["Overview 3"], deleted.Overviews!.Select(o => o.Name));
        Assert.Null(deleted.DeleteOverview("Overview 3").Overviews);
        Assert.Same(deleted, deleted.DeleteOverview("Nope"));
    }

    [Fact]
    public void A_layout_with_zone_cards_round_trips_through_lock_my_layouts_and_export()
    {
        var grid = new CardGrid([new("overview.cpu", 0, 0, 4, 3), Zone, Zone with { Col = 9, Name = "Copy" }], 18, 5);
        string expected = Json(grid.Normalise(CardCatalog.IsKnown).Cards);

        // saved on lock
        new PanelSettings(Locked: true, Grid: grid, CellSize: "medium").Save(FilePath);
        var locked = PanelSettings.Load(FilePath).Grid! with { Columns = 18, Rows = 5 };
        Assert.Equal(expected, Json(locked.Normalise(CardCatalog.IsKnown).Cards));

        // My layouts
        var layout = new SavedLayout(grid, "medium", DateTime.UtcNow, "Mine");
        Assert.Equal(expected, Json(layout.ToGrid().Cards));

        // export / import
        Directory.CreateDirectory(_dir);
        string file = Path.Combine(_dir, "layout.json");
        Assert.True(layout.SaveTo(file));
        Assert.Equal(expected, Json(SavedLayout.LoadFrom(file)!.ToGrid().Cards));
        Assert.Contains("\"name\": \"Copy\"", File.ReadAllText(file));
    }

    [Fact]
    public void Corrupt_file_gives_defaults_logs_once_and_can_be_overwritten()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(FilePath, "{ not json");
        Assert.Equal(PanelSettings.Default, PanelSettings.Load(FilePath));
        Assert.Single(Log.Recent.ToArray(), l => l.Contains("[WARN]") && l.Contains(_dir));

        new PanelSettings(Locked: true).Save(FilePath);
        Assert.True(PanelSettings.Load(FilePath).Locked);
    }
}

public class PanelLayoutTests
{
    static readonly MonitorRect Main = new(0, 0, 2560, 1440, true, @"\\.\DISPLAY1");
    static readonly MonitorRect Small = new(2560, 0, 1280, 400, false, @"\\.\DISPLAY2");
    static readonly MonitorRect Other = new(-1920, 0, 1920, 1080, false, @"\\.\DISPLAY3");
    static readonly MonitorRect[] All = [Main, Small, Other];

    [Fact]
    public void No_settings_is_todays_automatic_placement()
    {
        Assert.Equal(new LayoutResult(2560, 0, LayoutSource.Automatic), PanelLayout.Resolve(PanelSettings.Default, All));

        var noSmall = PanelLayout.Resolve(PanelSettings.Default, [Main, Other]);
        Assert.Equal((0, 0, LayoutSource.Automatic), (noSmall.X, noSmall.Y, noSmall.Source));
        Assert.Contains("No 1280×400 or 400×1280 monitor found", noSmall.Warning);
        Assert.Equal(PanelFit.Unscaled, noSmall.Fit);   // the fallback on the primary monitor is not scaled
    }

    [Fact]
    public void Position_beats_monitor_beats_automatic()
    {
        var monitor = PanelLayout.ToSaved(Other);
        var fit = new PanelFit(1920, 600, PanelTurn.None);
        Assert.Equal(new LayoutResult(-1920, 0, LayoutSource.Monitor) { Fit = fit }, PanelLayout.Resolve(new(Monitor: monitor), All));
        Assert.Equal(new LayoutResult(100, 50, LayoutSource.Position) { Fit = fit },
            PanelLayout.Resolve(new(Monitor: monitor, Position: new SavedPoint(100, 50)), All));
    }

    [Fact]
    public void Dragged_position_follows_its_monitor_when_the_desktop_layout_changes()
    {
        // Dropped on DISPLAY1 while it sat left of a 2560×1440 primary; after a reboot without that monitor, DISPLAY1 is
        // the primary at (0, 0). The panel keeps its spot on DISPLAY1.
        var settings = new PanelSettings(true, new SavedMonitor(@"\\.\DISPLAY1", -1920, 0, 1920, 1080), new SavedPoint(-1734, 260));
        var now = new[] { new MonitorRect(0, 0, 1920, 1080, true, @"\\.\DISPLAY1"), new MonitorRect(1920, 0, 1920, 1080, false, @"\\.\DISPLAY10") };
        var fit = new PanelFit(1920, 600, PanelTurn.None);
        Assert.Equal(new LayoutResult(186, 260, LayoutSource.Position) { Fit = fit }, PanelLayout.Resolve(settings, now));

        // With the original layout back, the original absolute position again.
        var before = new[] { new MonitorRect(-1920, 0, 1920, 1080, false, @"\\.\DISPLAY1"), Main };
        Assert.Equal(new LayoutResult(-1734, 260, LayoutSource.Position) { Fit = fit }, PanelLayout.Resolve(settings, before));
    }

    [Fact]
    public void Dragged_position_without_its_monitor_is_kept_if_still_on_screen()
    {
        var settings = new PanelSettings(Monitor: new SavedMonitor(@"\\.\DISPLAY9", 9000, 0, 800, 600), Position: new SavedPoint(100, 50));
        // Fitted to the monitor it is on now.
        Assert.Equal(new LayoutResult(100, 50, LayoutSource.Position) { Fit = new(2560, 800, PanelTurn.None) }, PanelLayout.Resolve(settings, All));
    }

    [Fact]
    public void Monitor_under_a_dropped_panel_is_the_one_showing_most_of_it()
    {
        Assert.Equal(Small, PanelLayout.MonitorUnder(2560, 0, All));
        Assert.Equal(Main, PanelLayout.MonitorUnder(2000, 100, All));     // 560 px on Main, 720 px on Small, but Small is only 400 high
        Assert.Equal(Other, PanelLayout.MonitorUnder(-1000, 900, All));   // straddles Other and Main; more on Other
        Assert.Null(PanelLayout.MonitorUnder(9000, 9000, All));
    }

    [Fact]
    public void Renamed_device_with_same_bounds_still_matches()
    {
        var saved = new SavedMonitor(@"\\.\DISPLAY9", Other.X, Other.Y, Other.Width, Other.Height);
        Assert.Equal(LayoutSource.Monitor, PanelLayout.Resolve(new(Monitor: saved), All).Source);
    }

    [Fact]
    public void Same_device_with_new_bounds_uses_the_current_bounds()
    {
        var saved = new SavedMonitor(Other.Device, -1280, 0, 1280, 1024);
        var r = PanelLayout.Resolve(new(Monitor: saved), All);
        Assert.Equal((Other.X, Other.Y, LayoutSource.Monitor), (r.X, r.Y, r.Source));
    }

    [Fact]
    public void Saved_monitor_gone_falls_back_with_a_warning()
    {
        var gone = new SavedMonitor(@"\\.\DISPLAY9", 9000, 0, 800, 600);
        var r = PanelLayout.Resolve(new(Monitor: gone), All);
        Assert.Equal((2560, 0, LayoutSource.Automatic), (r.X, r.Y, r.Source));
        Assert.Contains("was not found", r.Warning);
    }

    [Fact]
    public void Position_off_every_monitor_is_ignored()
    {
        var r = PanelLayout.Resolve(new(Position: new SavedPoint(5000, 3000)), All);
        Assert.Equal(LayoutSource.Automatic, r.Source);
        Assert.Contains("not on any connected monitor", r.Warning);

        // Mostly off-screen but a strip still visible counts as on-screen.
        Assert.Equal(LayoutSource.Position, PanelLayout.Resolve(new(Position: new SavedPoint(-1900 - 1280 + 100, 10)), All).Source);
    }

    // --- fitting the panel to its monitor ---

    static MonitorRect Mon(int w, int h) => new(0, 0, w, h, false, @"\\.\DISPLAY7");

    [Theory]
    [InlineData(1280, 400, 1280, 400, PanelTurn.None)]
    [InlineData(1920, 1080, 1920, 600, PanelTurn.None)]
    [InlineData(2560, 1440, 2560, 800, PanelTurn.None)]
    [InlineData(3840, 1000, 3200, 1000, PanelTurn.None)]       // wider than 3.2:1: the height limits it
    [InlineData(400, 1280, 400, 1280, PanelTurn.Clockwise)]
    [InlineData(1080, 1920, 600, 1920, PanelTurn.Clockwise)]
    [InlineData(800, 800, 800, 250, PanelTurn.None)]           // square counts as landscape
    public void Fit_scales_to_the_monitor_and_turns_on_portrait(int mw, int mh, int w, int h, PanelTurn turn) =>
        Assert.Equal(new PanelFit(w, h, turn), PanelLayout.Fit(Mon(mw, mh)));

    [Fact]
    public void Fit_turns_left_when_asked_only_on_portrait()
    {
        Assert.Equal(new PanelFit(400, 1280, PanelTurn.CounterClockwise), PanelLayout.Fit(Mon(400, 1280), turnLeft: true));
        Assert.Equal(new PanelFit(1280, 400, PanelTurn.None), PanelLayout.Fit(Mon(1280, 400), turnLeft: true));
    }

    [Fact]
    public void Fit_is_never_larger_than_the_monitor()
    {
        for (int w = 100; w <= 4000; w += 37)
            for (int h = 100; h <= 4000; h += 41)
            {
                var f = PanelLayout.Fit(Mon(w, h));
                Assert.True(f.Width <= w && f.Height <= h, $"{w}×{h} -> {f}");
                Assert.True(f.Width == w || f.Height == h, $"{w}×{h} -> {f} touches neither edge");
            }
    }

    [Fact]
    public void Automatic_finds_the_bar_screen_in_portrait_and_turns_the_panel()
    {
        var portraitBar = new MonitorRect(2560, 0, 400, 1280, false, @"\\.\DISPLAY2");
        var r = PanelLayout.Resolve(PanelSettings.Default, [Main, portraitBar, Other]);
        Assert.Equal(new LayoutResult(2560, 0, LayoutSource.Automatic) { Fit = new(400, 1280, PanelTurn.Clockwise) }, r);
        Assert.Equal(PanelTurn.CounterClockwise, PanelLayout.Resolve(new(PortraitTurnLeft: true), [Main, portraitBar]).Fit.Turn);

        // A 1280×400 monitor still wins over a 400×1280 one.
        Assert.Equal(Small.X, PanelLayout.Resolve(PanelSettings.Default, [portraitBar, Small]).X);
    }

    [Fact]
    public void Assigned_monitor_fits_the_panel()
    {
        var r = PanelLayout.Resolve(new(Monitor: PanelLayout.ToSaved(Main)), All);
        Assert.Equal(new LayoutResult(0, 0, LayoutSource.Monitor) { Fit = new(2560, 800, PanelTurn.None) }, r);
    }

    [Fact]
    public void Dragged_position_fits_its_drop_monitor()
    {
        var r = PanelLayout.Resolve(new(Monitor: PanelLayout.ToSaved(Other), Position: new SavedPoint(-1800, 300)), All);
        Assert.Equal(new LayoutResult(-1800, 300, LayoutSource.Position) { Fit = new(1920, 600, PanelTurn.None) }, r);
    }

    [Fact]
    public void Monitor_under_uses_the_panel_size()
    {
        // A 1920×600 panel at (1000, 0) shows 1560 px on Main and 1280×400 on Small: Main wins; at 1280×400 too.
        Assert.Equal(Main, PanelLayout.MonitorUnder(1000, 0, All, 1920, 600));
        // A tall 400×1280 panel just left of Small, mostly on Main.
        Assert.Equal(Main, PanelLayout.MonitorUnder(2400, 0, All, 400, 1280));
    }
}
