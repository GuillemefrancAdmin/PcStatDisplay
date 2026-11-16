using System.IO;
using System.Windows;
using PcStatDisplay.Hosting;
using PcStatDisplay.Services;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay;

public partial class App : Application
{
    PanelRuntime? _runtime;
    TrayIcon? _tray;
    readonly CancellationTokenSource _commands = new();

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool AttachConsole(int processId);

    /// <summary>The panel's command-line switches, so "Restart panel" can start the replacement the same way.</summary>
    public static string[] Args { get; private set; } = [];

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var args = Args = e.Args;
        // Per-user log: the panel runs unelevated and may be installed under Program Files.
        string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PcStatDisplay");
        Directory.CreateDirectory(logDir);
        Log.FilePath = Path.Combine(logDir, "panel.log");
        DispatcherUnhandledException += (_, ex) =>
        {
            Log.Error("Unhandled UI exception", ex.Exception);
            ex.Handled = true;
        };

        // --render out.png: draw the mock panel off-screen (layout checks without the bar screen).
        int render = Array.FindIndex(args, a => a.Equals("--render", StringComparison.OrdinalIgnoreCase));
        if (render >= 0 && render + 1 < args.Length)
        {
            Shutdown(PanelRenderer.Run(args[render + 1]));
            return;
        }

        // --move-to <target>: move the panel to a monitor (primary, auto, a number or a device name). A running panel
        // gets the command and moves at once; this start then only reports and exits.
        int moveAt = Array.FindIndex(args, a => a.Equals("--move-to", StringComparison.OrdinalIgnoreCase));
        string? moveTarget = moveAt >= 0 && moveAt + 1 < args.Length ? args[moveAt + 1] : null;
        if (moveAt >= 0)
        {
            Args = args = args.Where((_, i) => i != moveAt && i != moveAt + 1).ToArray();   // "Restart panel" doesn't repeat it
            if (moveTarget is null)
            {
                Report("error --move-to needs a target: primary, auto, a monitor number or a device name (e.g. DISPLAY3).");
                Shutdown(2);
                return;
            }
            if (PanelCommands.Send("move " + moveTarget) is { } answer)
            {
                Report(answer);
                Shutdown(answer.StartsWith("ok", StringComparison.Ordinal) ? 0 : 1);
                return;
            }
        }

        Log.Info($"Starting (args: {string.Join(' ', args)})");
        // --topmost: keep the panel above other windows.
        var window = new MainWindow(Has(args, "--topmost"));

        // --mock: the mock values, no hardware access.
        if (Has(args, "--mock"))
        {
            window.Panel.DataContext = new MainViewModel();
        }
        else
        {
            var vm = new MainViewModel(live: true);
            window.Panel.DataContext = vm;
            _runtime = new PanelRuntime(vm, Dispatcher);
            _runtime.Start();
        }
        if (moveTarget is not null) Report(window.MoveToTarget(moveTarget));   // no panel was running: applied before it shows
        window.Show();
        _tray = new TrayIcon(window.OpenMenuFromTray, window.BringToFront, window.TrayText);
        _ = PanelCommands.ListenAsync(line => Dispatcher.InvokeAsync(() => window.HandleCommand(line)).Task, _commands.Token);
    }

    /// <summary>A command's answer, in the log and on the console it was started from (if any).</summary>
    static void Report(string answer)
    {
        if (answer.StartsWith("error", StringComparison.Ordinal)) Log.Warn(answer); else Log.Info(answer);
        if (AttachConsole(-1)) Console.WriteLine(answer);   // -1: the parent process's console
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _commands.Cancel();
        _tray?.Dispose();
        _runtime?.Dispose();
        base.OnExit(e);
    }

    static bool Has(string[] args, string flag) => args.Contains(flag, StringComparer.OrdinalIgnoreCase);
}
