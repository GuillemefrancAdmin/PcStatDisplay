using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading.Channels;
using PcStatDisplay.Models;
using PcStatDisplay.Protocol;
using PcStatDisplay.Services;

namespace PcStatDisplay.Hosting;

/// <summary>
/// Serves sensor snapshots on the local pipe \\.\pipe\PcStatDisplay.Sensors: one NDJSON envelope per tick to every
/// connected panel, the latest one immediately on connect. The pipe is write-only from the service side (clients can't
/// send anything), closed to network logons, and each client has a one-deep queue so a slow or hung panel only ever
/// misses frames; a write blocked longer than <see cref="WriteTimeout"/> drops that client.
/// </summary>
public sealed class SnapshotPublisher : BackgroundService
{
    public const int MaxClients = 8;
    public static readonly TimeSpan WriteTimeout = TimeSpan.FromSeconds(2);

    readonly string _pipeName;
    readonly object _gate = new();
    readonly List<Client> _clients = [];
    string? _latest;
    long _seq;

    public SnapshotPublisher() : this(SensorProtocol.PipeName) { }

    /// <param name="pipeName">Tests use their own name so they can run next to an installed service.</param>
    public SnapshotPublisher(string pipeName) => _pipeName = pipeName;

    /// <summary>Connected clients right now (tests and logging).</summary>
    public int ClientCount { get { lock (_gate) return _clients.Count; } }

    /// <summary>Called on the sensor thread once per tick.</summary>
    public void Publish(PanelSnapshot snapshot)
    {
        string line = SensorProtocol.Serialize(
            new SnapshotEnvelope(SensorProtocol.Version, Interlocked.Increment(ref _seq), DateTimeOffset.UtcNow, snapshot));
        lock (_gate)
        {
            _latest = line;
            foreach (var c in _clients) c.Offer(line);
        }
    }

    /// <summary>
    /// SYSTEM, Administrators and the account running the service: full control (only they can create instances).
    /// Authenticated users: read only, enough to connect as a client. NETWORK: denied, so remote clients are refused.
    /// </summary>
    public static PipeSecurity CreateSecurity()
    {
        var security = new PipeSecurity();
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
            PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.FullControl, AccessControlType.Allow));
        if (WindowsIdentity.GetCurrent().User is { } self)
            security.AddAccessRule(new PipeAccessRule(self, PipeAccessRights.FullControl, AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null),
            PipeAccessRights.Read | PipeAccessRights.Synchronize, AccessControlType.Allow));
        return security;
    }

    NamedPipeServerStream CreateInstance(bool first) =>
        NamedPipeServerStreamAcl.Create(_pipeName, PipeDirection.Out, MaxClients, PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | (first ? PipeOptions.FirstPipeInstance : PipeOptions.None), 0, 0, CreateSecurity());

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        bool first = true;
        while (!ct.IsCancellationRequested)
        {
            NamedPipeServerStream server;
            try
            {
                server = CreateInstance(first);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // First instance: the name is taken (another service copy, or a process squatting on it).
                // Later: all MaxClients instances are in use. Either way, try again shortly.
                if (first) Log.Error($"Cannot create pipe \\\\.\\pipe\\{_pipeName}; is another instance running?", ex);
                await Task.Delay(TimeSpan.FromSeconds(first ? 5 : 1), ct).ConfigureAwait(false);
                continue;
            }
            if (first) Log.Info($"Publishing snapshots on \\\\.\\pipe\\{_pipeName}");
            first = false;

            try
            {
                await server.WaitForConnectionAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                break;
            }
            catch (IOException)
            {
                await server.DisposeAsync().ConfigureAwait(false);
                continue;
            }

            var client = new Client(server);
            lock (_gate)
            {
                _clients.Add(client);
                if (_latest is not null) client.Offer(_latest);
            }
            _ = PumpAsync(client, ct);
        }

        Client[] remaining;
        lock (_gate) remaining = [.. _clients];
        foreach (var c in remaining) c.Dispose();
    }

    async Task PumpAsync(Client client, CancellationToken ct)
    {
        try
        {
            await foreach (string line in client.Queue.Reader.ReadAllAsync(ct).ConfigureAwait(false))
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(WriteTimeout);
                byte[] bytes = System.Text.Encoding.UTF8.GetBytes(line + "\n");
                await client.Pipe.WriteAsync(bytes, timeout.Token).ConfigureAwait(false);
                await client.Pipe.FlushAsync(timeout.Token).ConfigureAwait(false);
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // Client went away, or its write blocked past the timeout.
        }
        finally
        {
            lock (_gate) _clients.Remove(client);
            client.Dispose();
        }
    }

    sealed class Client(NamedPipeServerStream pipe) : IDisposable
    {
        public NamedPipeServerStream Pipe { get; } = pipe;

        /// <summary>Latest-wins: a client that falls behind skips frames instead of queueing them.</summary>
        public Channel<string> Queue { get; } = Channel.CreateBounded<string>(
            new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });

        public void Offer(string line) => Queue.Writer.TryWrite(line);

        public void Dispose()
        {
            Queue.Writer.TryComplete();
            try { Pipe.Dispose(); } catch (IOException) { }
        }
    }
}
