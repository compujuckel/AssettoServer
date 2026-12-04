using System;
using System.Threading;
using System.Threading.Tasks;
using AssettoServer.Server.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Systemd;

namespace AssettoServer.Server;

public class SystemdNotifyService : BackgroundService
{
    private readonly ISystemdNotifier _notifier;
    private readonly EntryCarManager _entryCarManager;
    private readonly SessionManager _sessionManager;
    private readonly ACServerConfiguration _configuration;

    public SystemdNotifyService(ISystemdNotifier notifier, EntryCarManager entryCarManager, SessionManager sessionManager, ACServerConfiguration configuration)
    {
        _notifier = notifier;
        _entryCarManager = entryCarManager;
        _sessionManager = sessionManager;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_notifier.IsEnabled) return;
        
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        do
        {
            var sessionType = _sessionManager.CurrentSession.Configuration.Type;
            var track = _configuration.FullTrackName;
            var players = _entryCarManager.ConnectedCars.Count;
            _notifier.Notify(new ServiceState($"STATUS={sessionType} on {track}, {players} Players"));
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
