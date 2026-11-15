using System.Security.Principal;

namespace PcStatDisplay.Services;

public static class Elevation
{
    public static bool IsElevated { get; } = Check();

    static bool Check()
    {
        using var id = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }
}
