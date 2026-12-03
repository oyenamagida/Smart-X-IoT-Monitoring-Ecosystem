using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ITelemetryQueue
{
    /// <summary>Routes the packet to the priority queue when <see cref="QueuedPacket.IsCritical"/>, else to the FIFO queue.</summary>
    void Enqueue(QueuedPacket packet);

    /// <summary>Dequeues the next packet: priority queue first, then the standard queue in arrival order.</summary>
    bool TryDequeue(out QueuedPacket packet);

    /// <summary>Completes when at least one packet may be available (or the token is cancelled).</summary>
    Task WaitForPacketAsync(CancellationToken ct);

    QueueStatus GetStatus();
    void MarkProcessed(bool wasCritical);

    /// <summary>Demo/testing aid: while paused nothing is dequeued, so queue depths and ordering can be observed.</summary>
    void SetPaused(bool paused);
}

public sealed record QueueStatus(int StandardDepth, int PriorityDepth, long TotalEnqueued, long TotalProcessed, long PriorityProcessed, bool Paused);
