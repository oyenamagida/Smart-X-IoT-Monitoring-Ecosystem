using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class TelemetryQueue : ITelemetryQueue
{
    // WHY Queue<T>: normal telemetry must be processed strictly in arrival order (FIFO), so per-device
    // readings land in the history in the order the device sent them.
    private readonly Queue<QueuedPacket> _standard = new();

    // WHY PriorityQueue<TElement,TPriority>: critical alerts (power spike, low moisture, ...) must jump ahead
    // of any backlog of normal telemetry. Priority is (severity, sequence): lower severity number first, and
    // the sequence number keeps equal-severity packets in arrival order (PriorityQueue alone is not stable).
    private readonly PriorityQueue<QueuedPacket, (int Severity, long Sequence)> _priority = new();

    // Request threads enqueue while the BackgroundService dequeues, so every access goes through this lock.
    // The lock only guards the collections; the structures above stay the visible core.
    private readonly object _lock = new();

    // Wakes the worker when something is enqueued, so it does not need to poll.
    private readonly SemaphoreSlim _signal = new(0);

    private long _sequence;
    private long _totalEnqueued;
    private long _totalProcessed;
    private long _priorityProcessed;
    private bool _paused;

    public void Enqueue(QueuedPacket packet)
    {
        lock (_lock)
        {
            if (packet.IsCritical)
            {
                var severity = AlertRules.Priority(packet.CriticalReason ?? AlertType.PowerSpike);
                _priority.Enqueue(packet, (severity, _sequence++));
            }
            else
            {
                _standard.Enqueue(packet);
            }
            _totalEnqueued++;
        }
        _signal.Release();
    }

    public bool TryDequeue(out QueuedPacket packet)
    {
        lock (_lock)
        {
            if (_paused)
            {
                packet = null!;
                return false;
            }

            // Priority queue is always drained first.
            if (_priority.TryDequeue(out var critical, out _))
            {
                packet = critical;
                return true;
            }
            if (_standard.TryDequeue(out var normal))
            {
                packet = normal;
                return true;
            }
        }
        packet = null!;
        return false;
    }

    public Task WaitForPacketAsync(CancellationToken ct) => _signal.WaitAsync(ct);

    public void MarkProcessed(bool wasCritical)
    {
        lock (_lock)
        {
            _totalProcessed++;
            if (wasCritical) _priorityProcessed++;
        }
    }

    public void SetPaused(bool paused)
    {
        int waiting;
        lock (_lock)
        {
            _paused = paused;
            waiting = _standard.Count + _priority.Count;
        }

        // Signals consumed while paused were lost, so re-issue one per waiting packet on resume.
        if (!paused)
            for (var i = 0; i < waiting; i++) _signal.Release();
    }

    public QueueStatus GetStatus()
    {
        lock (_lock)
            return new QueueStatus(_standard.Count, _priority.Count, _totalEnqueued, _totalProcessed, _priorityProcessed, _paused);
    }
}
