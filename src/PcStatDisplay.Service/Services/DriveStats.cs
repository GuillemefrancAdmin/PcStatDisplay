using System.IO;

namespace PcStatDisplay.Services;

/// <summary>Used % and free GB (bytes / 1024³, like Explorer and AIDA64) from the file system.</summary>
public static class DriveStats
{
    public const double BytesPerGb = 1024d * 1024 * 1024;

    public static (double? UsedPercent, double? FreeGb) Read(string root)
    {
        try
        {
            var d = new DriveInfo(root);
            if (!d.IsReady || d.TotalSize <= 0) return (null, null);
            return ((d.TotalSize - d.TotalFreeSpace) * 100.0 / d.TotalSize, d.TotalFreeSpace / BytesPerGb);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            return (null, null);
        }
    }
}
