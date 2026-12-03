using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>Processes one dequeued packet: store, timeline, live device state, alerts, push notifications.</summary>
public interface ITelemetryProcessor
{
    Task<SensorReading?> ProcessAsync(QueuedPacket packet);
}
