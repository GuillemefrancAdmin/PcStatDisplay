using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using PcStatDisplay.Hosting;
using PcStatDisplay.Models;
using PcStatDisplay.Protocol;

namespace PcStatDisplay.Service.Tests;

public sealed class PublisherTests : IAsyncLifetime
{
    readonly string _name = "PcStatDisplay.Test." + Guid.NewGuid().ToString("N");
    SnapshotPublisher _publisher = null!;
    CancellationTokenSource _ticker = new();

    public async Task InitializeAsync()
    {
        _publisher = new SnapshotPublisher(_name);
        await _publisher.StartAsync(CancellationToken.None);
        // A sensor loop stand-in: one snapshot every 200 ms with a changing CPU load.
        _ = Task.Run(async () =>
        {
            for (int i = 0; !_ticker.IsCancellationRequested; i++)
            {
                _publisher.Publish(new PanelSnapshot { CpuLoad = i });
                try { await Task.Delay(200, _ticker.Token); } catch (OperationCanceledException) { }
            }
        });
    }

    public async Task DisposeAsync()
    {
        _ticker.Cancel();
        await _publisher.StopAsync(CancellationToken.None);
        _publisher.Dispose();
    }

    async Task<(NamedPipeClientStream Pipe, StreamReader Reader)> Connect()
    {
        var pipe = new NamedPipeClientStream(".", _name, PipeDirection.In, PipeOptions.Asynchronous);
        await pipe.ConnectAsync(5000);
        return (pipe, new StreamReader(pipe));
    }

    static async Task<SnapshotEnvelope> Next(StreamReader reader, TimeSpan within)
    {
        using var cts = new CancellationTokenSource(within);
        string? line = await reader.ReadLineAsync(cts.Token);
        Assert.NotNull(line);
        return Assert.IsType<EnvelopeResult.Ok>(SensorProtocol.Parse(line)).Envelope;
    }

    [Fact]
    public async Task Two_clients_get_a_snapshot_within_a_second_then_increasing_seq()
    {
        var (p1, r1) = await Connect();
        var (p2, r2) = await Connect();
        using (p1) using (p2)
        {
            foreach (var r in new[] { r1, r2 })
            {
                var a = await Next(r, TimeSpan.FromSeconds(1));
                var b = await Next(r, TimeSpan.FromSeconds(1));
                var c = await Next(r, TimeSpan.FromSeconds(1));
                Assert.True(a.Seq < b.Seq && b.Seq < c.Seq, $"seq {a.Seq}, {b.Seq}, {c.Seq}");
                Assert.Equal(SensorProtocol.Version, c.V);
                Assert.NotNull(c.Snapshot.CpuLoad);
            }
        }
    }

    [Fact]
    public async Task Closing_one_client_leaves_the_other_receiving()
    {
        var (p1, r1) = await Connect();
        var (p2, r2) = await Connect();
        await Next(r1, TimeSpan.FromSeconds(1));
        await Next(r2, TimeSpan.FromSeconds(1));
        p1.Dispose();

        using (p2)
        {
            long last = (await Next(r2, TimeSpan.FromSeconds(1))).Seq;
            for (int i = 0; i < 5; i++)
            {
                long seq = (await Next(r2, TimeSpan.FromSeconds(1))).Seq;
                Assert.True(seq > last);
                last = seq;
            }
            // The dropped client was noticed on a write; only p2 is left.
            Assert.Equal(1, _publisher.ClientCount);
        }
    }

    [Fact]
    public async Task Client_that_never_reads_does_not_stall_others()
    {
        var (stuck, _) = await Connect();          // never read: its pipe buffer fills, its writes block
        var (p2, r2) = await Connect();
        using (stuck) using (p2)
        {
            for (int i = 0; i < 10; i++) await Next(r2, TimeSpan.FromSeconds(1));
        }
    }

    [Fact]
    public async Task Pipe_acl_is_read_only_for_users_and_denies_network()
    {
        var (pipe, _) = await Connect();
        using (pipe)
        {
            var rules = pipe.GetAccessControl().GetAccessRules(true, false, typeof(SecurityIdentifier)).Cast<PipeAccessRule>().ToList();
            var network = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
            var users = new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null);
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            var self = WindowsIdentity.GetCurrent().User!;

            Assert.Contains(rules, r => r.IdentityReference.Equals(network) && r.AccessControlType == AccessControlType.Deny);
            var user = Assert.Single(rules, r => r.IdentityReference.Equals(users));
            Assert.Equal(AccessControlType.Allow, user.AccessControlType);
            Assert.Equal(0, (int)(user.PipeAccessRights & (PipeAccessRights.WriteData | PipeAccessRights.CreateNewInstance
                                                           | PipeAccessRights.ChangePermissions | PipeAccessRights.TakeOwnership)));
            Assert.True(user.PipeAccessRights.HasFlag(PipeAccessRights.ReadData));

            // Only SYSTEM, Administrators and the service's own account may create further instances.
            foreach (var r in rules.Where(r => r.AccessControlType == AccessControlType.Allow
                                               && r.PipeAccessRights.HasFlag(PipeAccessRights.CreateNewInstance)))
                Assert.True(r.IdentityReference.Equals(system) || r.IdentityReference.Equals(admins) || r.IdentityReference.Equals(self),
                            $"{r.IdentityReference} can create pipe instances");
        }
    }

    [Fact]
    public async Task Second_first_instance_with_the_same_name_fails()
    {
        var (pipe, _) = await Connect();   // the publisher's instance exists
        using (pipe)
        {
            Assert.ThrowsAny<Exception>(() =>
                new NamedPipeServerStream(_name, PipeDirection.Out, 1, PipeTransmissionMode.Byte, PipeOptions.FirstPipeInstance));
        }
    }
}
