using System.IO;
// PcStatDisplay.exe --move-to <target>: naming a monitor, and handing the command to the running panel.
using PcStatDisplay.Hosting;
using static PcStatDisplay.Hosting.MonitorPlacement;

namespace PcStatDisplay.Tests;

public class PanelCommandsTests
{
    static readonly List<MonitorRect> Monitors =
    [
        new(-1920, 347, 1920, 1080, false, @"\\.\DISPLAY2"),
        new(0, 0, 2560, 1440, true, @"\\.\DISPLAY10"),
        new(-3200, 773, 1280, 400, false, @"\\.\DISPLAY3"),
    ];

    [Theory]
    [InlineData("primary", @"\\.\DISPLAY10")]
    [InlineData("PRIMARY", @"\\.\DISPLAY10")]
    [InlineData("DISPLAY3", @"\\.\DISPLAY3")]
    [InlineData(@"\\.\display2", @"\\.\DISPLAY2")]
    public void Targets_name_a_monitor(string target, string device)
    {
        var m = PanelCommands.Resolve(target, Monitors, out bool automatic, out string? error);
        Assert.Null(error);
        Assert.False(automatic);
        Assert.Equal(device, m!.Value.Device);
    }

    [Fact]
    public void Numbers_follow_the_monitor_menu_and_auto_is_the_automatic_placement()
    {
        foreach (var (number, monitor) in Numbered(Monitors))
            Assert.Equal(monitor, PanelCommands.Resolve(number.ToString(), Monitors, out _, out _));
        Assert.Null(PanelCommands.Resolve("auto", Monitors, out bool automatic, out string? error));
        Assert.True(automatic);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("9", "there are 3")]
    [InlineData("DISPLAY7", "DISPLAY3")]
    [InlineData("left", "DISPLAY10")]
    public void Unknown_targets_say_what_exists(string target, string listed)
    {
        Assert.Null(PanelCommands.Resolve(target, Monitors, out bool automatic, out string? error));
        Assert.False(automatic);
        Assert.Contains(listed, error);
    }

    [Fact]
    public async Task A_command_reaches_the_running_panel_and_gets_its_answer()
    {
        string pipe = "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N");
        Assert.Null(PanelCommands.Send("move primary", 200, pipe));   // no panel listening
        using var stop = new CancellationTokenSource();
        var received = new List<string>();
        var listening = PanelCommands.ListenAsync(line => { received.Add(line); return Task.FromResult("ok Moved to DISPLAY10."); }, stop.Token, pipe);
        Assert.Equal("ok Moved to DISPLAY10.", await Task.Run(() => PanelCommands.Send("move primary", 3000, pipe)));
        Assert.Equal("ok Moved to DISPLAY10.", await Task.Run(() => PanelCommands.Send("move 2", 3000, pipe)));   // and again
        Assert.Equal(["move primary", "move 2"], received);
        stop.Cancel();
        await listening;
    }

    [Fact]
    public void The_tray_icon_is_drawn_at_the_size_asked()
    {
        using var icon = TrayIcon.Draw(32);
        Assert.Equal((32, 32), (icon.Width, icon.Height));
        using var bmp = icon.ToBitmap();
        Assert.True(bmp.GetPixel(16, 16).A > 0);     // the tile
        Assert.Equal(0, bmp.GetPixel(0, 0).A);        // rounded corner: transparent
    }

    [Fact]
    public void The_tray_tooltip_says_where_the_panel_is() => TestUi.Run(() =>
    {
        string dir = Path.Combine(Path.GetTempPath(), "PcStatDisplay.Tests." + Guid.NewGuid().ToString("N"));
        try
        {
            var w = new MainWindow(settingsPath: Path.Combine(dir, "panel-settings.json"));
            Assert.Equal("PcStatDisplay panel, on no monitor", w.TrayText());   // not shown yet
            w.Close();
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    });
}
