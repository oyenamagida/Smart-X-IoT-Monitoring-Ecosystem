using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class DeviceRegistry : IDeviceRegistry
{
    // WHY Dictionary<string, DeviceState>: every telemetry packet must find its device. A hash lookup by MAC
    // is O(1); the Part 1 sensor store scanned a List (O(n)) for every packet. Keys are case-insensitive
    // because devices report MACs with inconsistent casing.
    private readonly Dictionary<string, DeviceState> _devices = new(StringComparer.OrdinalIgnoreCase);

    // Secondary index so sensor-id based endpoints (timeline) also resolve in O(1).
    private readonly Dictionary<Guid, string> _macBySensorId = new();

    // Dictionary is not thread-safe: request threads, the worker and the simulator all touch it.
    private readonly object _lock = new();

    public void Register(Sensor sensor)
    {
        var path = new List<string>();
        for (var loc = sensor.Location; loc != null; loc = loc.ParentLocation!)
            path.Add(loc.Name);

        lock (_lock)
        {
            _devices[sensor.MacAddress] = new DeviceState
            {
                SensorId = sensor.Id,
                MacAddress = sensor.MacAddress,
                Category = sensor.Category,
                LocationPath = path,
                RegisteredAt = sensor.RegisteredAt,
                // Actuators start switched off until they report or are commanded.
                ActuatorState = sensor.Category == SensorCategory.Actuator ? false : null
            };
            _macBySensorId[sensor.Id] = sensor.MacAddress;
        }
    }

    public bool TryGet(string macAddress, out DeviceState state)
    {
        lock (_lock)
        {
            if (_devices.TryGetValue(macAddress.Trim(), out var live))
            {
                state = live.Clone();
                return true;
            }
        }
        state = null!;
        return false;
    }

    public bool TryGetBySensorId(Guid sensorId, out DeviceState state)
    {
        lock (_lock)
        {
            if (_macBySensorId.TryGetValue(sensorId, out var mac) && _devices.TryGetValue(mac, out var live))
            {
                state = live.Clone();
                return true;
            }
        }
        state = null!;
        return false;
    }

    public IReadOnlyList<DeviceState> GetAll()
    {
        lock (_lock)
            return _devices.Values.Select(d => d.Clone()).ToList();
    }

    public DeviceState? Update(string macAddress, Action<DeviceState> mutate)
    {
        lock (_lock)
        {
            if (!_devices.TryGetValue(macAddress.Trim(), out var live))
                return null;
            mutate(live);
            return live.Clone();
        }
    }
}
