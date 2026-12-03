namespace SmartX.Api.Models;

public sealed class SensorReading
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SensorId { get; set; }

    public DateTime Timestamp { get; set; }

    public string MetricName { get; set; } = string.Empty;

    public TelemetryValueType ValueType { get; set; }

    public string Value { get; set; } = string.Empty;

    public string? Unit { get; set; }
}