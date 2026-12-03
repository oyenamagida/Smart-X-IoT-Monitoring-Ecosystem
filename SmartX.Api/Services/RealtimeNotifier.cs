using Microsoft.AspNetCore.SignalR;
using SmartX.Api.DTOs;
using SmartX.Api.Hubs;

namespace SmartX.Api.Services;

public sealed class RealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<TelemetryHub> _hub;
    private readonly ILogger<RealtimeNotifier> _logger;

    public RealtimeNotifier(IHubContext<TelemetryHub> hub, ILogger<RealtimeNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task ReadingReceivedAsync(ReadingEventDto dto) => SendAsync(RealtimeEvents.ReadingReceived, dto);
    public Task AlertRaisedAsync(AlertEventDto dto) => SendAsync(RealtimeEvents.AlertRaised, dto);
    public Task AlertClearedAsync(AlertEventDto dto) => SendAsync(RealtimeEvents.AlertCleared, dto);
    public Task DeviceConnectedAsync(DeviceConnectionEventDto dto) => SendAsync(RealtimeEvents.DeviceConnected, dto);
    public Task DeviceDisconnectedAsync(DeviceConnectionEventDto dto) => SendAsync(RealtimeEvents.DeviceDisconnected, dto);
    public Task CommandExecutedAsync(CommandResponseDto dto) => SendAsync(RealtimeEvents.CommandExecuted, dto);
    public Task CommandUndoneAsync(CommandResponseDto dto) => SendAsync(RealtimeEvents.CommandUndone, dto);
    public Task InsightsUpdatedAsync(InsightsResponseDto dto) => SendAsync(RealtimeEvents.InsightsUpdated, dto);
    public Task TopologyChangedAsync(TopologyChangedEventDto dto) => SendAsync(RealtimeEvents.TopologyChanged, dto);

    private async Task SendAsync(string eventName, object payload)
    {
        try
        {
            await _hub.Clients.All.SendAsync(eventName, payload);
        }
        catch (Exception ex)
        {
            // A broken client connection must never break telemetry processing.
            _logger.LogWarning(ex, "Failed to push {Event}", eventName);
        }
    }
}
