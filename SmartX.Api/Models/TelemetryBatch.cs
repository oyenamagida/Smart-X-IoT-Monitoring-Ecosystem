namespace SmartX.Api.Models;

public class TelemetryBatch<T>
{
    public Guid SensorId { get; set; }

    public T[][] Readings { get; set; } = Array.Empty<T[]>();
}

