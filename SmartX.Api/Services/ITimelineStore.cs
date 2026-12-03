using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ITimelineStore
{
    /// <summary>Adds a reading to the sensor's timeline and returns the (possibly nudged) key it was stored under.</summary>
    DateTime Add(SensorReading reading);

    IReadOnlyList<SensorReading> Get(Guid sensorId, DateTime? from, DateTime? to, string? metric);
}
