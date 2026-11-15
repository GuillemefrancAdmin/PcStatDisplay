using System.IO;
using System.Windows;
using PcStatDisplay.Hosting;
using PcStatDisplay.Services;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay;

public partial class App : Application
{
    PanelRuntime? _runtime;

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
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _runtime?.Dispose();
        base.OnExit(e);
    }

    static bool Has(string[] args, string flag) => args.Contains(flag, StringComparer.OrdinalIgnoreCase);
}
