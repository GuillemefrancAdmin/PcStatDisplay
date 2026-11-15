using System.ComponentModel;
using System.ServiceProcess;
using PcStatDisplay.Protocol;

namespace PcStatDisplay.Services;

/// <summary>What <see cref="ServiceRestarter"/> needs from a Windows service (a seam for tests).</summary>
public interface IServiceControl : IDisposable
{
    ServiceControllerStatus Status { get; }
    void Stop();
    void Start();
    /// <exception cref="System.ServiceProcess.TimeoutException">The status wasn't reached in time.</exception>
    void WaitForStatus(ServiceControllerStatus status, TimeSpan timeout);
}

sealed class WindowsServiceControl(string name) : IServiceControl
{
    readonly ServiceController _sc = new(name);

    public ServiceControllerStatus Status { get { _sc.Refresh(); return _sc.Status; } }
    public void Stop() => _sc.Stop();
    public void Start() => _sc.Start();
    public void WaitForStatus(ServiceControllerStatus status, TimeSpan timeout) => _sc.WaitForStatus(status, timeout);
    public void Dispose() => _sc.Dispose();
}

/// <summary>
/// Stops and starts the sensor service without elevation. That works because install-service.ps1 gives the panel's
/// user the start and stop rights on this one service; an older install gets the access-denied message instead.
/// </summary>
public sealed class ServiceRestarter(Func<IServiceControl> open)
{
    public static readonly TimeSpan StepTimeout = TimeSpan.FromSeconds(20);

    /// <summary>Kept short: the panel's notice line fits about 60 characters.</summary>
    public const string AccessDeniedMessage = "Service restart denied: re-run install-service.ps1 as admin";

    const int ERROR_ACCESS_DENIED = 5, ERROR_SERVICE_DOES_NOT_EXIST = 1060;

    public ServiceRestarter() : this(() => new WindowsServiceControl(SensorProtocol.ServiceName)) { }

    /// <summary>Restarts the service; returns null on success, otherwise a short message for the panel.</summary>
    public Task<string?> RestartAsync() => Task.Run(Restart);

    string? Restart()
    {
        string step = "stop";
        try
        {
            using var service = open();
            if (service.Status != ServiceControllerStatus.Stopped)
            {
                if (service.Status != ServiceControllerStatus.StopPending) service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped, StepTimeout);
            }
            step = "start";
            service.Start();
            service.WaitForStatus(ServiceControllerStatus.Running, StepTimeout);
            Log.Info($"Restarted the {SensorProtocol.ServiceName} service from the panel menu.");
            return null;
        }
        catch (Exception ex)
        {
            string message = Describe(ex, step);
            Log.Warn($"{message} ({ex.GetType().Name}: {ex.Message}{(ex.InnerException is { } inner ? " / " + inner.Message : "")})");
            return message;
        }
    }

    public static string Describe(Exception ex, string step) => ex switch
    {
        System.ServiceProcess.TimeoutException =>
            $"Service restart failed: it didn't {step} within {StepTimeout.TotalSeconds:0} s",
        _ when Win32Error(ex) == ERROR_ACCESS_DENIED => AccessDeniedMessage,
        _ when Win32Error(ex) == ERROR_SERVICE_DOES_NOT_EXIST => "Service restart failed: the service is not installed",
        _ => $"Service restart failed: {(ex.InnerException ?? ex).Message}",
    };

    static int? Win32Error(Exception ex) => (ex as Win32Exception ?? ex.InnerException as Win32Exception)?.NativeErrorCode;
}
