using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>Pushes events to connected SignalR clients. Keeps SignalR out of the domain services.</summary>
public interface IRealtimeNotifier
{
    Task ReadingReceivedAsync(ReadingEventDto dto);
    Task AlertRaisedAsync(AlertEventDto dto);
    Task AlertClearedAsync(AlertEventDto dto);
    Task DeviceConnectedAsync(DeviceConnectionEventDto dto);
    Task DeviceDisconnectedAsync(DeviceConnectionEventDto dto);
    Task CommandExecutedAsync(CommandResponseDto dto);
    Task CommandUndoneAsync(CommandResponseDto dto);
    Task InsightsUpdatedAsync(InsightsResponseDto dto);
    Task TopologyChangedAsync(TopologyChangedEventDto dto);
}
