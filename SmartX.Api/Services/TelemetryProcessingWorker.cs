using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Background worker that drains the telemetry queues. TryDequeue always serves the priority queue first,
/// then the standard queue in arrival order.
/// </summary>
public sealed class TelemetryProcessingWorker : BackgroundService
{
    private readonly ITelemetryQueue _queue;
    private readonly ITelemetryProcessor _processor;
    private readonly ILogger<TelemetryProcessingWorker> _logger;

    public TelemetryProcessingWorker(ITelemetryQueue queue, ITelemetryProcessor processor,
        ILogger<TelemetryProcessingWorker> logger)
    {
        _queue = queue;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _queue.WaitForPacketAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            // Re-check the priority queue before every single packet so a critical packet that arrives
            // mid-backlog is served next, not after the whole backlog.
            if (!_queue.TryDequeue(out QueuedPacket packet))
                continue;

            try
            {
                await _processor.ProcessAsync(packet);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process packet {PacketId} from {Mac}", packet.PacketId, packet.MacAddress);
            }
            finally
            {
                _queue.MarkProcessed(packet.IsCritical);
            }
        }
    }
}
