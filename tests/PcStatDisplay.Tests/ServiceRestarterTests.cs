using System.ComponentModel;
using System.ServiceProcess;
using PcStatDisplay.Services;
using PcStatDisplay.ViewModels;

namespace PcStatDisplay.Tests;

public class ServiceRestarterTests
{
    sealed class FakeService : IServiceControl
    {
        public ServiceControllerStatus Status { get; set; } = ServiceControllerStatus.Running;
        public List<string> Calls { get; } = [];
        public Exception? ThrowOnStop, ThrowOnStart;
        public ServiceControllerStatus? NeverReaches;

        public void Stop()
        {
            Calls.Add("stop");
            if (ThrowOnStop is not null) throw ThrowOnStop;
            Status = ServiceControllerStatus.Stopped;
        }

        public void Start()
        {
            Calls.Add("start");
            if (ThrowOnStart is not null) throw ThrowOnStart;
            Status = ServiceControllerStatus.Running;
        }

        public void WaitForStatus(ServiceControllerStatus status, TimeSpan timeout)
        {
            Calls.Add($"wait {status}");
            if (status == NeverReaches) throw new System.ServiceProcess.TimeoutException("Time out has expired.");
        }

        public void Dispose() { }
    }

    static InvalidOperationException ScmError(int code) =>
        new("Cannot open service", new Win32Exception(code));

    [Fact]
    public async Task Restart_stops_then_starts()
    {
        var fake = new FakeService();
        Assert.Null(await new ServiceRestarter(() => fake).RestartAsync());
        Assert.Equal(["stop", "wait Stopped", "start", "wait Running"], fake.Calls);
    }

    [Fact]
    public async Task Stopped_service_is_only_started()
    {
        var fake = new FakeService { Status = ServiceControllerStatus.Stopped };
        Assert.Null(await new ServiceRestarter(() => fake).RestartAsync());
        Assert.Equal(["start", "wait Running"], fake.Calls);
    }

    [Fact]
    public async Task Access_denied_gets_the_reinstall_message()
    {
        var fake = new FakeService { ThrowOnStop = ScmError(5) };
        Assert.Equal(ServiceRestarter.AccessDeniedMessage, await new ServiceRestarter(() => fake).RestartAsync());
        Assert.DoesNotContain("start", fake.Calls);
    }

    [Fact]
    public async Task Timeout_names_the_step()
    {
        var fake = new FakeService { NeverReaches = ServiceControllerStatus.Running };
        Assert.Equal("Service restart failed: it didn't start within 20 s", await new ServiceRestarter(() => fake).RestartAsync());

        var stuck = new FakeService { NeverReaches = ServiceControllerStatus.Stopped };
        Assert.Equal("Service restart failed: it didn't stop within 20 s", await new ServiceRestarter(() => stuck).RestartAsync());
    }

    [Fact]
    public void Other_errors_are_described()
    {
        Assert.Equal("Service restart failed: the service is not installed", ServiceRestarter.Describe(ScmError(1060), "stop"));
        Assert.Equal("Service restart failed: boom", ServiceRestarter.Describe(new InvalidOperationException("x", new Exception("boom")), "start"));
    }

    [Fact]
    public async Task Missing_service_is_reported_by_the_real_controller()
    {
        var restarter = new ServiceRestarter(() => new WindowsServiceControl("PcStatDisplay.NoSuchService"));
        Assert.Equal("Service restart failed: the service is not installed", await restarter.RestartAsync());
    }
}

public class ActionNoticeTests
{
    [Fact]
    public void Action_notice_wins_over_the_feed_until_cleared()
    {
        var vm = new MainViewModel(live: true);
        vm.ApplyFeedState(live: false, SensorFeed.NotRunningNotice);
        Assert.Equal(SensorFeed.NotRunningNotice, vm.Notice);

        vm.ShowActionNotice(ServiceRestarter.AccessDeniedMessage);
        Assert.Equal(ServiceRestarter.AccessDeniedMessage, vm.Notice);

        vm.ApplyFeedState(live: true, notice: null);   // the feed recovers meanwhile
        Assert.Equal(ServiceRestarter.AccessDeniedMessage, vm.Notice);

        vm.ClearActionNotice();
        Assert.Null(vm.Notice);
    }

    [Fact]
    public void Cleared_action_notice_restores_the_current_feed_notice()
    {
        var vm = new MainViewModel(live: true);
        vm.ShowActionNotice("x");
        vm.ApplyFeedState(live: false, SensorFeed.StaleNotice);
        vm.ClearActionNotice();
        Assert.Equal(SensorFeed.StaleNotice, vm.Notice);
        Assert.Equal(TimeSpan.FromSeconds(10), MainViewModel.ActionNoticeDuration);
    }
}
