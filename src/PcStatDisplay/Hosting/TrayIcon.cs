using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace PcStatDisplay.Hosting;

/// <summary>
/// The panel's icon in the notification area. A click (left or right) opens the panel's own menu (the same as
/// right-clicking the panel: Canvas, Move to monitor, Lock, Restart, Close…), so everything stays reachable when the
/// panel is on a screen out of reach; a double-click brings the panel to the front. The tooltip says where the panel is.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    readonly Forms.NotifyIcon _icon;
    readonly Icon _image;

    /// <param name="openMenu">Opens the panel's menu at the pointer.</param>
    /// <param name="bringToFront">Brings the panel to the front.</param>
    /// <param name="tooltip">The tooltip text, asked again each time the pointer comes over the icon.</param>
    public TrayIcon(Action openMenu, Action bringToFront, Func<string> tooltip)
    {
        _image = Draw();
        _icon = new Forms.NotifyIcon { Icon = _image, Text = Short(tooltip()), Visible = true };
        _icon.MouseUp += (_, e) => { if (e.Button is Forms.MouseButtons.Left or Forms.MouseButtons.Right) openMenu(); };
        _icon.MouseDoubleClick += (_, _) => bringToFront();
        _icon.MouseMove += (_, _) => _icon.Text = Short(tooltip());
    }

    /// <summary>The notification-area tooltip is limited to 127 characters.</summary>
    static string Short(string text) => text.Length <= 127 ? text : text[..124] + "...";

    /// <summary>The icon: a dark rounded tile with a ring gauge in the panel's CPU → GPU colours.</summary>
    internal static Icon Draw(int size = 32)
    {
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            float r = size * 0.2f;
            using var tile = new GraphicsPath();
            tile.AddArc(0, 0, 2 * r, 2 * r, 180, 90);
            tile.AddArc(size - 2 * r - 1, 0, 2 * r, 2 * r, 270, 90);
            tile.AddArc(size - 2 * r - 1, size - 2 * r - 1, 2 * r, 2 * r, 0, 90);
            tile.AddArc(0, size - 2 * r - 1, 2 * r, 2 * r, 90, 90);
            tile.CloseFigure();
            using (var bg = new SolidBrush(Color.FromArgb(255, 16, 20, 28))) g.FillPath(bg, tile);
            float pad = size * 0.2f, w = size * 0.14f;
            var ring = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
            using (var track = new Pen(Color.FromArgb(255, 48, 54, 66), w)) g.DrawArc(track, ring, 135, 270);
            using var arc = new LinearGradientBrush(ring, Color.FromArgb(255, 255, 112, 67), Color.FromArgb(255, 255, 77, 141), 0f);
            arc.InterpolationColors = new ColorBlend
            {
                Colors = [Color.FromArgb(255, 255, 112, 67), Color.FromArgb(255, 118, 210, 63), Color.FromArgb(255, 255, 77, 141)],
                Positions = [0f, 0.5f, 1f],
            };
            using (var pen = new Pen(arc, w) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawArc(pen, ring, 135, 200);
        }
        IntPtr handle = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
        _image.Dispose();
    }
}
