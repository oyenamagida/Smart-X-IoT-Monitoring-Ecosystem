namespace SmartX.Api.Models;

/// <summary>A validated telemetry packet waiting in the standard or priority queue.</summary>
public sealed class QueuedPacket
{
    public Guid PacketId { get; set; } = Guid.NewGuid();
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public TelemetryValueType ValueType { get; set; }
    public string RawValue { get; set; } = string.Empty;
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
    public bool IsCritical { get; set; }
    public AlertType? CriticalReason { get; set; }
}
