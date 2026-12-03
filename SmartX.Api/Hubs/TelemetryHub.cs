using Microsoft.AspNetCore.SignalR;

namespace SmartX.Api.Hubs;

/// <summary>
/// Server-to-client push hub at /hubs/telemetry. Clients only listen; there are no client-callable methods.
/// Event names and payloads: see <see cref="SmartX.Api.DTOs.RealtimeEvents"/> and API_CONTRACT.md.
/// </summary>
public sealed class TelemetryHub : Hub
{
}
