using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class InMemoryTelemetryStore :ITelemetryStore
{
private readonly List<SensorReading> _readings = new();

   public Task<SensorReading> AddAsync(SensorReading reading)
   {

_readings.Add(reading);
return Task.FromResult(reading);

   }

   public Task<IReadOnlyList<SensorReading>> GetBySensorIdAsync(Guid sensorId)
   {

var result = _readings
        .Where(x => x.SensorId == sensorId)
        .ToList();

    return Task.FromResult<IReadOnlyList<SensorReading>>(result);
}

}