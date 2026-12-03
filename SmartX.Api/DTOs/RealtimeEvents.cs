using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

/// <summary>SignalR event names pushed on the hub at /hubs/telemetry.</summary>
public static class RealtimeEvents
{
    public const string ReadingReceived = "readingReceived";
    public const string AlertRaised = "alertRaised";
    public const string AlertCleared = "alertCleared";
    public const string DeviceConnected = "deviceConnected";
    public const string DeviceDisconnected = "deviceDisconnected";
    public const string CommandExecuted = "commandExecuted";
    public const string CommandUndone = "commandUndone";
    public const string InsightsUpdated = "insightsUpdated";
    public const string TopologyChanged = "topologyChanged";
}

public sealed class ReadingEventDto
{
    public Guid ReadingId { get; set; }
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public string MetricName { get; set; } = string.Empty;
    public TelemetryValueType ValueType { get; set; }
    public string Value { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public bool WasCritical { get; set; }
    public AlertState AlertState { get; set; }
}

public sealed class AlertEventDto
{
    public string MacAddress { get; set; } = string.Empty;
    public AlertType AlertType { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Value { get; set; }
    public DateTime Timestamp { get; set; }
}

public sealed class DeviceConnectionEventDto
{
    public string MacAddress { get; set; } = string.Empty;
    public bool Connected { get; set; }
    public DateTime Timestamp { get; set; }
    public DateTime? LastSeen { get; set; }
}
