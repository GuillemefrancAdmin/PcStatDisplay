using System.Windows;
using System.Windows.Threading;

namespace PcStatDisplay.Tests;

/// <summary>
/// The panel's XAML takes its colours, fonts, styles and converter from the application resources (App.xaml), so tests
/// that build PanelView or MainWindow share one STA thread that owns an Application with the same dictionaries.
/// </summary>
static class TestUi
{
    static readonly Lazy<Dispatcher> Thread = new(() =>
    {
        Dispatcher? dispatcher = null;
        using var ready = new ManualResetEventSlim();
        var t = new System.Threading.Thread(() =>
        {
            var app = Application.Current ?? new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            foreach (var name in new[] { "Colors", "Fonts", "Menu" })
                app.Resources.MergedDictionaries.Add(new ResourceDictionary
                {
                    Source = new Uri($"pack://application:,,,/PcStatDisplay;component/Theme/{name}.xaml"),
                });
            app.Resources["Fmt"] = new PcStatDisplay.Theme.FormatConverter();
            dispatcher = Dispatcher.CurrentDispatcher;
            ready.Set();
            Dispatcher.Run();
        }) { IsBackground = true };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        ready.Wait();
        return dispatcher!;
    });

    public static void Run(Action action) => Thread.Value.Invoke(action);
}
