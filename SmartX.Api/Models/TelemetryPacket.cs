namespace SmartX.Api.Models;

public class TelemetryPacket<T>
{
    public Guid Id { get; set; }

    public Guid SensorId { get; set; }

    public DateTime Timestamp { get; set; }

    public T Value { get; set; } = default!;

    public string? Unit { get; set; }

    public string? PacketType { get; set; }
}