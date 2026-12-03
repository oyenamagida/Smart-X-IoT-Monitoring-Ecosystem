using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class DeviceService : IDeviceService
{
    private readonly IDeviceRegistry _registry;
    private readonly IActiveAlertStore _alerts;
    private readonly IActivityLog _log;

    public DeviceService(IDeviceRegistry registry, IActiveAlertStore alerts, IActivityLog log)
    {
        _registry = registry;
        _alerts = alerts;
        _log = log;
    }

    public Task<IReadOnlyList<DeviceStateDto>> SearchAsync(DeviceQueryDto query)
    {
        var text = query.Search?.Trim();
        var hasText = !string.IsNullOrEmpty(text);

        IEnumerable<DeviceState> devices = _registry.GetAll();

        if (query.Category != null)
            devices = devices.Where(d => d.Category == query.Category);

        if (query.AlertState != null)
            devices = devices.Where(d => d.AlertState == query.AlertState);

        if (hasText)
        {
            devices = devices.Where(d =>
                d.MacAddress.Contains(text!, StringComparison.OrdinalIgnoreCase) ||
                d.LocationPath.Any(l => l.Contains(text!, StringComparison.OrdinalIgnoreCase)) ||
                d.LatestByMetric.Keys.Any(m => m.Contains(text!, StringComparison.OrdinalIgnoreCase)));
        }

        // Record the search for the predictive engine.
        if (hasText || query.Category != null || query.AlertState != null)
        {
            var label = hasText ? text! : string.Join(" ", new[]
            {
                query.Category != null ? $"category={query.Category}" : null,
                query.AlertState != null ? $"alertState={query.AlertState}" : null
            }.Where(x => x != null));

            _log.Record(new ActivityEvent
            {
                Type = ActivityType.Search,
                Key = ActivityKeys.Search(label),
                Description = $"Searched devices: {label}"
            });
        }

        IReadOnlyList<DeviceStateDto> result = devices
            .OrderBy(d => d.Category).ThenBy(d => d.LocationName).ThenBy(d => d.MacAddress)
            .Select(ToDto)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<DeviceStateDto?> GetAsync(string macAddress)
    {
        // O(1) dictionary lookup.
        return Task.FromResult(_registry.TryGet(macAddress, out var state) ? ToDto(state) : null);
    }

    public Task<ActiveAlertsResponseDto> GetActiveAlertsAsync()
    {
        var alerts = new List<ActiveAlertDto>();
        foreach (var key in _alerts.GetAll())
        {
            var parts = key.Split('|');
            if (parts.Length == 2 && Enum.TryParse<AlertType>(parts[1], out var type))
                alerts.Add(new ActiveAlertDto { Key = key, MacAddress = parts[0], AlertType = type });
        }

        return Task.FromResult(new ActiveAlertsResponseDto { Count = alerts.Count, Alerts = alerts });
    }

    private DeviceStateDto ToDto(DeviceState d) => new()
    {
        SensorId = d.SensorId,
        MacAddress = d.MacAddress,
        Category = d.Category,
        Location = d.LocationName,
        LocationPath = d.LocationPath,
        RegisteredAt = d.RegisteredAt,
        LastSeen = d.LastSeenUtc,
        ActuatorState = d.ActuatorState,
        AlertState = d.AlertState,
        ActiveAlerts = Enum.GetValues<AlertType>().Where(t => _alerts.IsActive(d.MacAddress, t)).ToList(),
        LastReading = d.LastReading,
        LatestMetrics = d.LatestByMetric.ToDictionary(kv => kv.Key, kv => kv.Value.Value)
    };
}
