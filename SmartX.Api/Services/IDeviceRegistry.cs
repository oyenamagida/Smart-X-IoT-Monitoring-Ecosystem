using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>Live device dictionary (MAC -> DeviceState). Singleton: it owns the dictionary.</summary>
public interface IDeviceRegistry
{
    void Register(Sensor sensor);
    bool TryGet(string macAddress, out DeviceState state);
    bool TryGetBySensorId(Guid sensorId, out DeviceState state);
    IReadOnlyList<DeviceState> GetAll();

    /// <summary>Runs <paramref name="mutate"/> on the live state under the registry lock. Returns a snapshot, or null if unknown.</summary>
    DeviceState? Update(string macAddress, Action<DeviceState> mutate);
}
