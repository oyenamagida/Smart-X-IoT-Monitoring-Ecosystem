namespace SmartX.Web.Models;

public class SensorReading
{
    public Guid Id { get; set; }
    public Guid SensorId { get; set; }
    public DateTime Timestamp { get; set; }
    public string MetricName { get; set; } = string.Empty;
    public TelemetryValueType ValueType { get; set; }
    public string Value { get; set; } = string.Empty;
    public string? Unit { get; set; }
}