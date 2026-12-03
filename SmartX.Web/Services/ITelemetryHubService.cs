using SmartX.Web.Models;

namespace SmartX.Web.Services;

public enum HubConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

/// <summary>
/// The app-wide SignalR connection to /hubs/telemetry. Scoped (one per Blazor circuit), so exactly one connection
/// exists however many pages are visited; it is disposed with the circuit.
/// </summary>
public interface ITelemetryHubService : IAsyncDisposable
{
    HubConnectionStatus Status { get; }

    /// <summary>Starts the connection once. Safe to call repeatedly; keeps retrying in the background if the API is down.</summary>
    Task EnsureStartedAsync();

    event Action<HubConnectionStatus>? StatusChanged;

    /// <summary>Raised after the first successful connect and after every automatic reconnect: callers should re-sync from REST.</summary>
    event Action? Connected;

    event Action<ReadingEventDto>? ReadingReceived;
    event Action<AlertEventDto>? AlertRaised;
    event Action<AlertEventDto>? AlertCleared;
    event Action<DeviceConnectionEventDto>? DeviceConnected;
    event Action<DeviceConnectionEventDto>? DeviceDisconnected;
    event Action<CommandResponseDto>? CommandExecuted;
    event Action<CommandResponseDto>? CommandUndone;
    event Action<InsightsResponseDto>? InsightsUpdated;

    /// <summary>Part 3: a mesh node's status changed (fail/recover, or a Part 2 disconnect/reconnect).</summary>
    event Action<TopologyChangedEventDto>? TopologyChanged;
}
