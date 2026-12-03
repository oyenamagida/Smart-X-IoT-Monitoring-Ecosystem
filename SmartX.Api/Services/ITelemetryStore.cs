using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ITelemetryStore
{
    Task<SensorReading> AddAsync(SensorReading reading);
    Task<IReadOnlyList<SensorReading>> GetBySensorIdAsync(Guid sensorId);
 
}