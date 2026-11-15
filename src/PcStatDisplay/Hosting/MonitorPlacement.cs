using System.Runtime.InteropServices;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Monitor enumeration and window placement in physical pixels (the manifest is PerMonitorV2-aware), with SetWindowPos,
/// so DPI scaling on the main monitor can't shift the panel. Where the panel goes is decided by <see cref="PanelLayout"/>.
/// </summary>
static partial class MonitorPlacement
{
    public const int PanelWidth = 1280, PanelHeight = 400;

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    unsafe struct MONITORINFOEX
    {
        public int cbSize;
        public RECT rcMonitor, rcWork;
        public uint dwFlags;
        public fixed char szDevice[32];
    }

    const uint MONITORINFOF_PRIMARY = 1;
    const int GWL_EXSTYLE = -20;
    const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000, WS_EX_TRANSPARENT = 0x20, WS_EX_NOACTIVATE = 0x8000000;
    const uint SWP_NOACTIVATE = 0x10, SWP_NOZORDER = 0x4, SWP_SHOWWINDOW = 0x40, SWP_FRAMECHANGED = 0x20;
    const uint SWP_NOMOVE = 0x2, SWP_NOSIZE = 0x1;
    static readonly nint HWND_TOPMOST = -1, HWND_NOTOPMOST = -2;

    delegate bool MonitorEnumProc(nint hMonitor, nint hdc, nint lprcMonitor, nint dwData);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplayMonitors(nint hdc, nint lprcClip, MonitorEnumProc lpfnEnum, nint dwData);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetMonitorInfo(nint hMonitor, ref MONITORINFOEX lpmi);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetWindowRect(nint hWnd, out RECT rect);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint hWnd, int nIndex, nint dwNewLong);

    /// <param name="Device">GDI device name, e.g. <c>\\.\DISPLAY2</c>.</param>
    public readonly record struct MonitorRect(int X, int Y, int Width, int Height, bool Primary, string Device = "");

    public static unsafe List<MonitorRect> Monitors()
    {
        var list = new List<MonitorRect>();
        EnumDisplayMonitors(0, 0, (h, _, _, _) =>
        {
            var mi = new MONITORINFOEX { cbSize = sizeof(MONITORINFOEX) };
            if (GetMonitorInfo(h, ref mi))
            {
                var r = mi.rcMonitor;
                list.Add(new MonitorRect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top,
                    (mi.dwFlags & MONITORINFOF_PRIMARY) != 0, new string(mi.szDevice)));
            }
            return true;
        }, 0);
        return list;
    }

    /// <summary>Monitors numbered for the menu: left to right, then top to bottom, starting at 1.</summary>
    public static List<(int Number, MonitorRect Monitor)> Numbered(IEnumerable<MonitorRect> monitors) =>
        monitors.OrderBy(m => m.X).ThenBy(m => m.Y).Select((m, i) => (i + 1, m)).ToList();

    /// <summary>"2: 1280×400 at (2560, 0)", or "1: 2560×1440 (primary)".</summary>
    public static string Label(int number, MonitorRect m) =>
        m.Primary ? $"{number}: {m.Width}×{m.Height} (primary)" : $"{number}: {m.Width}×{m.Height} at ({m.X}, {m.Y})";

    /// <summary>The monitor's model name when Windows reports one, otherwise its device name without <c>\\.\</c> ("DISPLAY3").</summary>
    public static string DisplayName(MonitorRect m, string? friendlyName) =>
        !string.IsNullOrWhiteSpace(friendlyName) ? friendlyName.Trim()
        : m.Device.StartsWith(@"\\.\") ? m.Device[4..] : m.Device;

    /// <summary>Second line of the identify label: "DELL U2720Q · 2560×1440".</summary>
    public static string IdentifyDetail(MonitorRect m, string? friendlyName) =>
        $"{DisplayName(m, friendlyName)} · {m.Width}×{m.Height}";

    /// <summary>The whole identify label on one line: "2 · DELL U2720Q · 2560×1440".</summary>
    public static string IdentifyText(int number, MonitorRect m, string? friendlyName) =>
        $"{number} · {IdentifyDetail(m, friendlyName)}";

    /// <summary>The identify label's size and top-left corner: centred, at most 560×240 and 60 % of the monitor.</summary>
    public static (int X, int Y, int Width, int Height) IdentifyBounds(MonitorRect m)
    {
        int w = Math.Min(560, m.Width * 6 / 10), h = Math.Min(240, m.Height * 6 / 10);
        return (m.X + (m.Width - w) / 2, m.Y + (m.Height - h) / 2, w, h);
    }

    /// <summary>Puts a window at the given bounds, topmost, without activating it.</summary>
    public static void PlaceTopmost(nint hwnd, (int X, int Y, int Width, int Height) b) =>
        SetWindowPos(hwnd, HWND_TOPMOST, b.X, b.Y, b.Width, b.Height, SWP_NOACTIVATE | SWP_SHOWWINDOW);

    /// <summary>The 1280×400 monitor, else a 400×1280 one (the same screen in portrait), or 1280×400 at the primary monitor's origin.</summary>
    public static (MonitorRect Target, bool Found) Target(IReadOnlyList<MonitorRect> monitors)
    {
        var panel = monitors.FirstOrDefault(m => m.Width == PanelWidth && m.Height == PanelHeight);
        if (panel != default) return (panel, true);
        panel = monitors.FirstOrDefault(m => m.Width == PanelHeight && m.Height == PanelWidth);
        if (panel != default) return (panel, true);
        var primary = monitors.FirstOrDefault(m => m.Primary);
        return (new MonitorRect(primary.X, primary.Y, PanelWidth, PanelHeight, true, primary.Device ?? ""), false);
    }

    /// <summary>Puts the window at (x, y), width×height physical pixels.</summary>
    public static void PlaceAt(nint hwnd, int x, int y, int width, int height, bool topmost) =>
        SetWindowPos(hwnd, topmost ? HWND_TOPMOST : HWND_NOTOPMOST, x, y, width, height, SWP_NOACTIVATE | SWP_SHOWWINDOW);

    /// <summary>The window's top-left corner in physical pixels.</summary>
    public static (int X, int Y) Position(nint hwnd) =>
        GetWindowRect(hwnd, out var r) ? (r.Left, r.Top) : (0, 0);

    /// <summary>Sets the window back to width×height physical pixels where it is (after a DPI change while dragged).</summary>
    public static void KeepPanelSize(nint hwnd, int width, int height) =>
        SetWindowPos(hwnd, 0, 0, 0, width, height, SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);

    /// <summary>WS_EX_TOOLWINDOW (and not APPWINDOW) keeps the window out of the taskbar and Alt-Tab.</summary>
    public static void MakeToolWindow(nint hwnd, bool clickThrough = false)
    {
        long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        ex = (ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW;
        // Click-through (needs a layered window, i.e. AllowsTransparency) and never activated.
        if (clickThrough) ex |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, (nint)ex);
        SetWindowPos(hwnd, 0, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    // --- monitor model names (display configuration API, as Windows Settings uses) ---

    [StructLayout(LayoutKind.Sequential)]
    struct LUID { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    struct PATH_SOURCE_INFO { public LUID adapterId; public uint id, modeInfoIdx, statusFlags; }

    [StructLayout(LayoutKind.Sequential)]
    struct PATH_TARGET_INFO
    {
        public LUID adapterId;
        public uint id, modeInfoIdx;
        public int outputTechnology, rotation, scaling;
        public uint refreshNumerator, refreshDenominator;
        public int scanLineOrdering, targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PATH_INFO { public PATH_SOURCE_INFO sourceInfo; public PATH_TARGET_INFO targetInfo; public uint flags; }

    /// <summary>DISPLAYCONFIG_MODE_INFO: only its size matters here (64 bytes, 8-byte aligned).</summary>
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    struct MODE_INFO { public long first; }

    [StructLayout(LayoutKind.Sequential)]
    struct DEVICE_INFO_HEADER { public int type; public uint size; public LUID adapterId; public uint id; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    unsafe struct SOURCE_DEVICE_NAME { public DEVICE_INFO_HEADER header; public fixed char viewGdiDeviceName[32]; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    unsafe struct TARGET_DEVICE_NAME
    {
        public DEVICE_INFO_HEADER header;
        public uint flags;
        public int outputTechnology;
        public ushort edidManufactureId, edidProductCodeId;
        public uint connectorInstance;
        public fixed char monitorFriendlyDeviceName[64];
        public fixed char monitorDevicePath[128];
    }

    const uint QDC_ONLY_ACTIVE_PATHS = 2;
    const int DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1, DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    const int ERROR_SUCCESS = 0, ERROR_INSUFFICIENT_BUFFER = 122;

    [LibraryImport("user32.dll")]
    private static partial int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [LibraryImport("user32.dll")]
    private static unsafe partial int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, PATH_INFO* pathArray,
        ref uint numModeInfoArrayElements, MODE_INFO* modeInfoArray, nint currentTopologyId);

    [LibraryImport("user32.dll")]
    private static unsafe partial int DisplayConfigGetDeviceInfo(DEVICE_INFO_HEADER* requestPacket);

    /// <summary>A monitor's model name ("" if Windows has none) and hardware path, which stays the same across reboots
    /// (unlike <c>\\.\DISPLAYn</c>): <c>\\?\DISPLAY#GSM5B7F#5&amp;1a2b&amp;0&amp;UID4353#{...}</c>.</summary>
    public readonly record struct MonitorInfo(string FriendlyName, string DevicePath);

    /// <summary>
    /// Model names by GDI device name (<c>\\.\DISPLAY2</c> → "DELL U2720Q"), from the monitors' EDID. Empty, and logged,
    /// when Windows can't say; callers then fall back to the device name (<see cref="DisplayName"/>).
    /// </summary>
    public static IReadOnlyDictionary<string, string> FriendlyNames() =>
        MonitorInfos().Where(i => i.Value.FriendlyName.Length > 0)
            .ToDictionary(i => i.Key, i => i.Value.FriendlyName, StringComparer.OrdinalIgnoreCase);

    /// <summary>Model name and hardware path by GDI device name. Empty, and logged, when Windows can't say.</summary>
    public static unsafe IReadOnlyDictionary<string, MonitorInfo> MonitorInfos()
    {
        var infos = new Dictionary<string, MonitorInfo>(StringComparer.OrdinalIgnoreCase);
        PATH_INFO[] paths;
        uint pathCount;
        int error;
        do
        {
            error = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out uint modeCount);
            if (error != ERROR_SUCCESS) break;
            paths = new PATH_INFO[pathCount];
            var modes = new MODE_INFO[modeCount];
            fixed (PATH_INFO* p = paths)
            fixed (MODE_INFO* m = modes)
                error = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, p, ref modeCount, m, 0);
            if (error == ERROR_SUCCESS)
            {
                for (int i = 0; i < pathCount; i++)
                {
                    var source = new SOURCE_DEVICE_NAME();
                    source.header = new DEVICE_INFO_HEADER
                    {
                        type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME, size = (uint)sizeof(SOURCE_DEVICE_NAME),
                        adapterId = paths[i].sourceInfo.adapterId, id = paths[i].sourceInfo.id,
                    };
                    var target = new TARGET_DEVICE_NAME();
                    target.header = new DEVICE_INFO_HEADER
                    {
                        type = DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME, size = (uint)sizeof(TARGET_DEVICE_NAME),
                        adapterId = paths[i].targetInfo.adapterId, id = paths[i].targetInfo.id,
                    };
                    if (DisplayConfigGetDeviceInfo(&source.header) != ERROR_SUCCESS) continue;
                    if (DisplayConfigGetDeviceInfo(&target.header) != ERROR_SUCCESS) continue;
                    string device = new string(source.viewGdiDeviceName).TrimEnd('\0');
                    string name = new string(target.monitorFriendlyDeviceName).TrimEnd('\0').Trim();
                    string path = new string(target.monitorDevicePath).TrimEnd('\0').Trim();
                    // A cloned source has several targets: keep the first one.
                    infos.TryAdd(device, new MonitorInfo(name, path));
                }
                return infos;
            }
        } while (error == ERROR_INSUFFICIENT_BUFFER);   // a monitor came or went between the two calls
        Log.Warn($"Couldn't read the monitor names (error {error}); showing device names instead.");
        return infos;
    }
}
