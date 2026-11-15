using System.Runtime.InteropServices;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Turns one monitor's Windows orientation by 90° (Settings → Display → Display orientation), saved by Windows for the
/// current user so it survives reboots. Works without administrator rights (no CDS_GLOBAL).
/// </summary>
static partial class ScreenRotation
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    unsafe struct DEVMODE
    {
        public fixed char dmDeviceName[32];
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        public fixed char dmFormName[32];
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public uint dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }

    const int ENUM_CURRENT_SETTINGS = -1;
    const uint DM_DISPLAYORIENTATION = 0x80, DM_PELSWIDTH = 0x80000, DM_PELSHEIGHT = 0x100000;
    const uint CDS_UPDATEREGISTRY = 0x1, CDS_TEST = 0x2;
    const int DISP_CHANGE_SUCCESSFUL = 0, DISP_CHANGE_RESTART = 1, DISP_CHANGE_BADMODE = -2, DISP_CHANGE_NOTUPDATED = -3;

    [LibraryImport("user32.dll", EntryPoint = "EnumDisplaySettingsExW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool EnumDisplaySettingsEx(string deviceName, int modeNum, ref DEVMODE devMode, uint flags);

    [LibraryImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int ChangeDisplaySettingsEx(string deviceName, ref DEVMODE devMode, nint hwnd, uint flags, nint lParam);

    /// <summary>
    /// The DMDO_* orientation (0–3) after a 90° turn. DMDO_90 is "Portrait", the picture turned counter-clockwise, so
    /// clockwise goes down the values and counter-clockwise up.
    /// </summary>
    public static int Next(int orientation, bool clockwise) => (orientation + (clockwise ? 3 : 1)) % 4;

    /// <summary>Width and height after a 90° turn: always swapped.</summary>
    public static (int Width, int Height) Turned(int width, int height) => (height, width);

    /// <summary>Degrees shown in the log for a DMDO_* value.</summary>
    public static int Degrees(int orientation) => orientation * 90;

    /// <summary>Asks the driver whether the turn would be accepted, without changing anything. Null if it would.</summary>
    public static string? Test(string device, bool clockwise) => Change(device, o => Next(o, clockwise), CDS_TEST, out _);

    /// <summary>Same as <see cref="Test"/> for an absolute DMDO_* orientation.</summary>
    public static string? TestOrientation(string device, int orientation) => Change(device, _ => orientation, CDS_TEST, out _);

    /// <summary>
    /// Turns the monitor by 90°. Returns null when done, otherwise why not; <paramref name="description"/> is the log
    /// line ("\\.\DISPLAY2 to 90° (1280×400 → 400×1280)").
    /// </summary>
    public static string? Rotate(string device, bool clockwise, out string description) =>
        Change(device, o => Next(o, clockwise), CDS_UPDATEREGISTRY, out description);

    /// <summary>Sets the monitor to a DMDO_* orientation (0–3), saved by Windows. Same results as <see cref="Rotate"/>.</summary>
    public static string? SetOrientation(string device, int orientation, out string description) =>
        Change(device, _ => orientation, CDS_UPDATEREGISTRY, out description);

    /// <summary>The monitor's DMDO_* orientation (0–3), or null if Windows can't say.</summary>
    public static unsafe int? Current(string device)
    {
        var dm = new DEVMODE { dmSize = (ushort)sizeof(DEVMODE) };
        return EnumDisplaySettingsEx(device, ENUM_CURRENT_SETTINGS, ref dm, 0) ? (int)dm.dmDisplayOrientation : null;
    }

    static unsafe string? Change(string device, Func<int, int> target, uint flags, out string description)
    {
        description = "";
        var dm = new DEVMODE { dmSize = (ushort)sizeof(DEVMODE) };
        if (!EnumDisplaySettingsEx(device, ENUM_CURRENT_SETTINGS, ref dm, 0))
            return $"Couldn't read the settings of {device}.";
        int from = (int)dm.dmDisplayOrientation, to = target(from);
        // Width and height swap between landscape and portrait only.
        var (w, h) = from % 2 != to % 2 ? Turned((int)dm.dmPelsWidth, (int)dm.dmPelsHeight) : ((int)dm.dmPelsWidth, (int)dm.dmPelsHeight);
        description = $"{device} to {Degrees(to)}° ({dm.dmPelsWidth}×{dm.dmPelsHeight} → {w}×{h})";
        dm.dmDisplayOrientation = (uint)to;
        dm.dmPelsWidth = (uint)w;
        dm.dmPelsHeight = (uint)h;
        dm.dmFields = DM_DISPLAYORIENTATION | DM_PELSWIDTH | DM_PELSHEIGHT;
        return Error(ChangeDisplaySettingsEx(device, ref dm, 0, flags, 0));
    }

    /// <summary>Message for a DISP_CHANGE_* result; null on success.</summary>
    public static string? Error(int code) => code switch
    {
        DISP_CHANGE_SUCCESSFUL => null,
        DISP_CHANGE_BADMODE => "Couldn't rotate the screen: the graphics driver doesn't support this orientation.",
        DISP_CHANGE_RESTART => "Couldn't rotate the screen now: Windows needs a restart to apply it.",
        DISP_CHANGE_NOTUPDATED => "Couldn't rotate the screen: Windows couldn't save the setting.",
        _ => $"Couldn't rotate the screen: Windows refused the change (code {code}).",
    };
}
