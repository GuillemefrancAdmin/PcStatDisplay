using System.IO;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Holds an exclusive handle on service.lock for the whole life of the process, so only one sensor service can run at
/// a time.
///
/// The Service Control Manager does not start a second copy of a running service, but the ways this program gets
/// started do overlap: a foreground run from a console, a service deleted while its process was still alive and then
/// re-created, and the restart-on-failure rule racing the install script's own Start-Service. Two publishers on one
/// pipe name is what makes the panel's readings jump, so the process that loses the lock says so and leaves rather
/// than fighting for it. The handle is closed by the OS when the process dies, so a crash never leaves a stale lock.
/// </summary>
public sealed class SingleInstanceGuard
{
    /// <summary>Next to service.log, in the machine-wide ProgramData directory the service already owns.</summary>
    public static string DefaultPath() =>
        Path.Combine(Path.GetDirectoryName(Log.FilePath) ?? AppContext.BaseDirectory, "service.lock");

    readonly string _path;
    FileStream? _lock;

    public SingleInstanceGuard() : this(DefaultPath()) { }

    public SingleInstanceGuard(string path) => _path = path;

    /// <summary>
    /// Takes the lock. False means another process already holds it: the caller logs it and exits, do not keep running.
    /// A filesystem problem of its own (read-only directory, disk full) never stops the service from starting.
    /// </summary>
    public bool TryAcquire()
    {
        try
        {
            _lock = new FileStream(_path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            _lock.SetLength(0);
            _lock.Write(System.Text.Encoding.UTF8.GetBytes($"pid {Environment.ProcessId}"));
            _lock.Flush();
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The exclusive open is what decides, so nothing is checked before it: a probe and then an open would
            // leave room for another process to take the lock in between. A sharing violation means someone else
            // holds it and this process must leave; any other filesystem problem is ours to report, not a reason
            // to stop the service.
            if (ex is IOException && Held(_path)) return false;
            Log.Warn($"Could not take the single-instance lock, starting anyway: {ex.GetType().Name}: {ex.Message}");
            return true;
        }
    }

    /// <summary>
    /// True when the lock file is open somewhere else. Opening a file that is held with FileShare.None fails for
    /// every other holder, in this process or another, so the failure itself is the answer - no message matching.
    /// Only a sharing violation counts: a missing file or a permissions problem is not evidence of another holder.
    /// The OS closes the handle when the holder dies, which is why a crash cannot leave a stale lock behind.
    /// </summary>
    static bool Held(string path)
    {
        try
        {
            using var probe = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return false;
        }
        catch (FileNotFoundException) { return false; }
        catch (DirectoryNotFoundException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        catch (IOException) { return true; }
    }

    /// <summary>Releases the lock. The process would do this on exit anyway; this makes the order explicit.</summary>
    public void Release()
    {
        if (_lock is null) return;
        try { _lock.Dispose(); } catch (IOException) { }
        _lock = null;
    }
}
