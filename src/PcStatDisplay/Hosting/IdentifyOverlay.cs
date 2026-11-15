using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using PcStatDisplay.Theme;

namespace PcStatDisplay.Hosting;

/// <summary>
/// "Identify monitors" label for one monitor: the monitor's number, large, over its name and resolution, on a card in
/// the panel's colours. Topmost, never activated and click-through, so other apps keep focus and input. Placed in
/// physical pixels at <see cref="MonitorPlacement.IdentifyBounds"/>; the Viewbox scales the card to it at any DPI.
/// </summary>
sealed class IdentifyOverlay : Window
{
    public IdentifyOverlay(int number, MonitorPlacement.MonitorRect monitor, string? friendlyName)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;   // layered window: needed for click-through and the rounded corners
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Focusable = false;
        IsHitTestVisible = false;
        Title = "PcStatDisplay – " + MonitorPlacement.IdentifyText(number, monitor, friendlyName);
        var bounds = MonitorPlacement.IdentifyBounds(monitor);
        Width = bounds.Width;   // until SourceInitialized places it in physical pixels
        Height = bounds.Height;
        Content = Card(number, MonitorPlacement.IdentifyDetail(monitor, friendlyName));

        SourceInitialized += (_, _) =>
        {
            nint hwnd = new WindowInteropHelper(this).Handle;
            MonitorPlacement.MakeToolWindow(hwnd, clickThrough: true);
            MonitorPlacement.PlaceTopmost(hwnd, bounds);
        };
    }

    /// <summary>The label's content, 560×240 before scaling.</summary>
    public static FrameworkElement Card(int number, string detail)
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = number.ToString(),
            FontFamily = new FontFamily("Bahnschrift"),
            FontSize = 120,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Palette.Text),
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, -14, 0, -10),
        });
        stack.Children.Add(new TextBlock
        {
            Text = detail,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = 26,
            Foreground = new SolidColorBrush(Palette.Muted),
            HorizontalAlignment = HorizontalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
        });
        var card = new Border
        {
            Width = 560,
            Height = 240,
            Background = new SolidColorBrush(Palette.Card),
            BorderBrush = new SolidColorBrush(Palette.CardEdge),
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 8, 20, 16),
            Child = stack,
        };
        return new Viewbox { Stretch = Stretch.Uniform, Child = card };
    }
}
