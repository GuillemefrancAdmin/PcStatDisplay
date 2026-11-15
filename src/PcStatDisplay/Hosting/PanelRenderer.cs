using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Hosting;

/// <summary>
/// `--render out.png`: draws the panel off-screen with the mock values at 96 DPI, so the layout can be checked
/// without the bar screen or the sensor service.
/// </summary>
static class PanelRenderer
{
    public static int Run(string path)
    {
        var view = new PanelView { DataContext = new MainViewModel() };
        view.Measure(new Size(1280, 400));
        view.Arrange(new Rect(0, 0, 1280, 400));
        view.UpdateLayout();

        var bmp = new RenderTargetBitmap(1280, 400, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(view);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using var fs = File.Create(Path.GetFullPath(path));
        png.Save(fs);
        return 0;
    }
}
