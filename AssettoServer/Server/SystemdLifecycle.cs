using System.Threading;
using System.Threading.Tasks;
using AssettoServer.Utils;
using Microsoft.Extensions.Hosting.Systemd;

namespace AssettoServer.Server;

public class SystemdLifecycle : HostedLifecycleService
{
    private readonly ISystemdNotifier _notifier;

    public SystemdLifecycle(ISystemdNotifier notifier)
    {
        _notifier = notifier;
    }

    public override Task StartedAsync(CancellationToken cancellationToken)
    {
        _notifier.Notify(ServiceState.Ready);
        return Task.CompletedTask;
    }

    public override Task StoppingAsync(CancellationToken cancellationToken)
    {
        var state = Program.IsRestarting ? new ServiceState("RELOADING=1") : ServiceState.Stopping;
        _notifier.Notify(state);
        return Task.CompletedTask;
    }
}
