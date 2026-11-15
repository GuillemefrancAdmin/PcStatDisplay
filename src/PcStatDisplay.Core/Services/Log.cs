using System.Diagnostics;
using System.IO;

namespace PcStatDisplay.Services;

/// <summary>
/// Append-only log, mirrored to the debugger. Each program sets <see cref="FilePath"/> at startup (service:
/// %ProgramData%\PcStatDisplay\service.log, panel: %LocalAppData%\PcStatDisplay\panel.log). When the file passes
/// <see cref="MaxBytes"/> it is renamed to "*.1" (replacing the previous one), so a log never takes more than about
/// twice that on disk.
/// </summary>
public static class Log
{
    static readonly object Gate = new();

    public static string FilePath { get; set; } = Path.Combine(AppContext.BaseDirectory, "PcStatDisplay.log");

    public static long MaxBytes { get; set; } = 1024 * 1024;

    /// <summary>Lines written this session, newest last. Lets tests and the UI inspect warnings.</summary>
    public static List<string> Recent { get; } = [];

    public static void Info(string message) => Write("INFO", message);

    public static void Warn(string message) => Write("WARN", message);

    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message}: {ex.GetType().Name}: {ex.Message}");

    static void Write(string level, string message)
    {
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message}";
        Debug.WriteLine(line);
        lock (Gate)
        {
            Recent.Add(line);
            if (Recent.Count > 200) Recent.RemoveAt(0);
            try
            {
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length >= MaxBytes) File.Move(FilePath, FilePath + ".1", overwrite: true);
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
