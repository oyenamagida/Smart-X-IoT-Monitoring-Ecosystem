using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Marks devices that have been silent for longer than SmartX:DisconnectAfterSeconds as disconnected.
/// The HashSet.Add result guarantees one disconnect alert per outage, however many scans see it.
/// </summary>
public sealed class DisconnectMonitor : BackgroundService
{
    private readonly IDeviceRegistry _registry;
    private readonly IActiveAlertStore _alerts;
    private readonly IActivityLog _log;
    private readonly IRealtimeNotifier _notifier;
    private readonly IInsightService _insights;
    private readonly SmartXOptions _options;

    public DisconnectMonitor(IDeviceRegistry registry, IActiveAlertStore alerts, IActivityLog log,
        IRealtimeNotifier notifier, IInsightService insights, IOptions<SmartXOptions> options)
    {
        _registry = registry;
        _alerts = alerts;
        _log = log;
        _notifier = notifier;
        _insights = insights;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(Math.Max(1, _options.DisconnectScanIntervalSeconds)));

        while (await WaitAsync(timer, stoppingToken))
            await ScanAsync();
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }

    /// <summary>One scan pass (public so it can be exercised directly).</summary>
    public async Task ScanAsync()
    {
        var now = DateTime.UtcNow;
        var threshold = TimeSpan.FromSeconds(_options.DisconnectAfterSeconds);
        var newlyDisconnected = false;

        foreach (var device in _registry.GetAll())
        {
            var reference = device.LastSeenUtc ?? device.RegisteredAt;
            if (now - reference <= threshold)
                continue;

            // false => this outage was already reported; never process a duplicate disconnect alert.
            if (!_alerts.TryRaise(device.MacAddress, AlertType.Disconnected))
                continue;

            _registry.Update(device.MacAddress, d => d.AlertState = AlertState.Disconnected);
            newlyDisconnected = true;

            _log.Record(new ActivityEvent
            {
                Type = ActivityType.Alert, MacAddress = device.MacAddress,
                Key = ActivityKeys.Alert(AlertType.Disconnected, device.MacAddress),
                Description = $"Disconnected: {device.LocationName}"
            });

            await _notifier.DeviceDisconnectedAsync(new DeviceConnectionEventDto
                { MacAddress = device.MacAddress, Connected = false, Timestamp = now, LastSeen = device.LastSeenUtc });
            await _notifier.AlertRaisedAsync(new AlertEventDto
            {
                MacAddress = device.MacAddress, AlertType = AlertType.Disconnected, Timestamp = now,
                Message = $"No data from {device.LocationName} for more than {_options.DisconnectAfterSeconds}s."
            });
        }

        if (newlyDisconnected)
            await _notifier.InsightsUpdatedAsync(_insights.GetInsights());
    }
}
