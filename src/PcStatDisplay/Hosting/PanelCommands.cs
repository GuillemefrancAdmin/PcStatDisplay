using System.IO;
using System.IO.Pipes;
using PcStatDisplay.Services;
using static PcStatDisplay.Hosting.MonitorPlacement;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Commands for the running panel from the command line: <c>PcStatDisplay.exe --move-to &lt;target&gt;</c>. A running
/// panel listens on a per-user pipe; a second start with a command hands it over and exits, so the panel moves live.
/// When no panel runs, the command is applied to the settings before the panel starts.
/// </summary>
internal static class PanelCommands
{
    /// <summary>The pipe a running panel listens on (one per Windows user).</summary>
    public static string PipeName => "PcStatDisplay.Panel." + Environment.UserName;

    /// <summary>
    /// The monitor <paramref name="target"/> names: <c>primary</c>, a number as in Move to monitor (1, 2…), or a device
    /// name (<c>DISPLAY3</c> or <c>\\.\DISPLAY3</c>, case ignored). <c>auto</c> / <c>automatic</c> means the automatic
    /// placement: <paramref name="automatic"/> true and no monitor. Null with <paramref name="error"/> set when nothing matches.
    /// </summary>
    public static MonitorRect? Resolve(string target, IReadOnlyList<MonitorRect> monitors, out bool automatic, out string? error)
    {
        automatic = false;
        error = null;
        string t = target.Trim();
        if (t.Equals("auto", StringComparison.OrdinalIgnoreCase) || t.Equals("automatic", StringComparison.OrdinalIgnoreCase))
        {
            automatic = true;
            return null;
        }
        if (t.Equals("primary", StringComparison.OrdinalIgnoreCase))
        {
            if (monitors.FirstOrDefault(m => m.Primary) is { Device.Length: > 0 } p) return p;
            error = "No primary monitor found.";
            return null;
        }
        var numbered = Numbered(monitors);
        if (int.TryParse(t, out int n))
        {
            if (numbered.FirstOrDefault(x => x.Number == n) is { Monitor.Device.Length: > 0 } hit) return hit.Monitor;
            error = $"No monitor {n}: there are {numbered.Count} ({string.Join(", ", numbered.Select(x => Label(x.Number, x.Monitor)))}).";
            return null;
        }
        string device = t.StartsWith(@"\\.\", StringComparison.Ordinal) ? t : @"\\.\" + t;
        if (monitors.FirstOrDefault(m => m.Device.Equals(device, StringComparison.OrdinalIgnoreCase)) is { Device.Length: > 0 } d) return d;
        error = $"No monitor \"{target}\". Use primary, auto, a number (1–{numbered.Count}) or a device name ({string.Join(", ", monitors.Select(m => m.Device.Replace(@"\\.\", "")))}).";
        return null;
    }

    /// <summary>
    /// Sends <paramref name="command"/> to the running panel and returns its answer ("ok …" or "error …"); null when no
    /// panel is running (or it doesn't answer within the timeout).
    /// </summary>
    public static string? Send(string command, int timeoutMs = 1500, string? pipeName = null)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", pipeName ?? PipeName, PipeDirection.InOut);
            pipe.Connect(timeoutMs);
            // both leave the pipe open: closing one would close it under the other
            using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
            using var reader = new StreamReader(pipe, leaveOpen: true);
            writer.WriteLine(command);
            return reader.ReadLine();
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            return null;
        }
    }

    /// <summary>
    /// Listens for commands until <paramref name="stop"/> is cancelled; each command line is answered with what
    /// <paramref name="handle"/> returns (run on the caller's choice of thread).
    /// </summary>
    public static async Task ListenAsync(Func<string, Task<string>> handle, CancellationToken stop, string? pipeName = null)
    {
        while (!stop.IsCancellationRequested)
        {
            try
            {
                await using var pipe = new NamedPipeServerStream(pipeName ?? PipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await pipe.WaitForConnectionAsync(stop);
                using var reader = new StreamReader(pipe, leaveOpen: true);
                await using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
                string? line = await reader.ReadLineAsync(stop);
                if (line is not null) await writer.WriteLineAsync(await handle(line));
            }
            catch (OperationCanceledException) { return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Log.Warn($"Panel command pipe: {ex.Message}");
                await Task.Delay(500, stop).ContinueWith(_ => { });
            }
        }
    }
}
