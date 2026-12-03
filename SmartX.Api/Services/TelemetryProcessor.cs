using Microsoft.Extensions.Options;
using SmartX.Api.Configuration;
using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class TelemetryProcessor : ITelemetryProcessor
{
    private readonly ITelemetryStore _store;
    private readonly ITimelineStore _timeline;
    private readonly ITelemetryTreeStore _tree;
    private readonly IDeviceRegistry _registry;
    private readonly IActiveAlertStore _alerts;
    private readonly IActivityLog _log;
    private readonly IRealtimeNotifier _notifier;
    private readonly IInsightService _insights;
    private readonly SmartXOptions _options;

    public TelemetryProcessor(ITelemetryStore store, ITimelineStore timeline, ITelemetryTreeStore tree,
        IDeviceRegistry registry, IActiveAlertStore alerts, IActivityLog log, IRealtimeNotifier notifier,
        IInsightService insights, IOptions<SmartXOptions> options)
    {
        _store = store;
        _timeline = timeline;
        _tree = tree;
        _registry = registry;
        _alerts = alerts;
        _log = log;
        _notifier = notifier;
        _insights = insights;
        _options = options.Value;
    }

    public async Task<SensorReading?> ProcessAsync(QueuedPacket packet)
    {
        // O(1) dictionary lookup instead of scanning the sensor list.
        if (!_registry.TryGet(packet.MacAddress, out var device))
            return null;

        // 1. parse -> TelemetryPacket<T> -> SensorReading, stamped with its arrival time
        var reading = TelemetryParser.ToReading(packet.PacketId, device.SensorId, packet.ReceivedAt,
            packet.MetricName, packet.ValueType, packet.RawValue);

        // 2. persist + timeline (SortedDictionary) + Part 3 AVL tree (per-sensor range queries)
        await _store.AddAsync(reading);
        _timeline.Add(reading);
        _tree.Insert(reading);

        // 3. recovery from disconnect: the HashSet entry is removed as soon as the device reports again
        var recovered = _alerts.Clear(device.MacAddress, AlertType.Disconnected);

        // 4. alert evaluation (critical conditions raise / clear unique alerts)
        var critical = AlertRules.Evaluate(_options, device.Category, reading.MetricName, reading.ValueType, reading.Value);
        var raised = new List<AlertType>();
        var cleared = new List<AlertType>();

        foreach (var type in AlertTypesFor(reading.MetricName))
        {
            if (type == critical)
            {
                if (_alerts.TryRaise(device.MacAddress, type))   // false => duplicate, already active
                    raised.Add(type);
            }
            else if (_alerts.Clear(device.MacAddress, type))
            {
                cleared.Add(type);
            }
        }

        // 5. update live device state
        var isActuatorState = device.Category == SensorCategory.Actuator && reading.ValueType == TelemetryValueType.Bool;
        var updated = _registry.Update(device.MacAddress, d =>
        {
            d.LastReading = reading;
            d.LatestByMetric[reading.MetricName] = reading;
            d.LastSeenUtc = DateTime.UtcNow;
            if (isActuatorState)
                d.ActuatorState = bool.Parse(reading.Value);

            d.AlertState = AnyMetricAlertActive(d.MacAddress) ? AlertState.Critical : AlertState.Normal;
        })!;

        // 6. push to clients
        await _notifier.ReadingReceivedAsync(new ReadingEventDto
        {
            ReadingId = reading.Id, SensorId = reading.SensorId, MacAddress = updated.MacAddress,
            Category = updated.Category, MetricName = reading.MetricName, ValueType = reading.ValueType,
            Value = reading.Value, Timestamp = reading.Timestamp, WasCritical = critical != null,
            AlertState = updated.AlertState
        });

        if (recovered)
        {
            await _notifier.DeviceConnectedAsync(new DeviceConnectionEventDto
                { MacAddress = updated.MacAddress, Connected = true, Timestamp = DateTime.UtcNow, LastSeen = updated.LastSeenUtc });
            await _notifier.AlertClearedAsync(AlertEvent(updated.MacAddress, AlertType.Disconnected, "Device is reporting again.", null));
        }

        foreach (var type in cleared)
            await _notifier.AlertClearedAsync(AlertEvent(updated.MacAddress, type, "Reading is back within limits.", reading.Value));

        foreach (var type in raised)
        {
            _log.Record(new ActivityEvent
            {
                Type = ActivityType.Alert, MacAddress = updated.MacAddress,
                Key = ActivityKeys.Alert(type, updated.MacAddress),
                Description = $"{type} on {updated.LocationName}"
            });
            await _notifier.AlertRaisedAsync(AlertEvent(updated.MacAddress, type,
                $"{type} at {updated.LocationName}: {reading.MetricName} = {reading.Value}", reading.Value));
        }

        if (raised.Count > 0)
            await _notifier.InsightsUpdatedAsync(_insights.GetInsights());

        return reading;
    }

    private static IEnumerable<AlertType> AlertTypesFor(string metricName)
    {
        if (MetricNames.Is(metricName, MetricNames.PowerWattage))
            return new[] { AlertType.PowerSpike, AlertType.OutOfRange };
        if (MetricNames.Is(metricName, MetricNames.SoilMoisture))
            return new[] { AlertType.LowMoisture, AlertType.OutOfRange };
        return Array.Empty<AlertType>();
    }

    private bool AnyMetricAlertActive(string mac) =>
        _alerts.IsActive(mac, AlertType.PowerSpike) || _alerts.IsActive(mac, AlertType.LowMoisture) ||
        _alerts.IsActive(mac, AlertType.OutOfRange);

    private static AlertEventDto AlertEvent(string mac, AlertType type, string message, string? value) => new()
    {
        MacAddress = mac, AlertType = type, Message = message, Value = value, Timestamp = DateTime.UtcNow
    };
}
