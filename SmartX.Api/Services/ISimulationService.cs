using SmartX.Api.DTOs;

namespace SmartX.Api.Services;

public interface ISimulationService
{
    /// <summary>Sends a critical reading through the normal ingest path so it lands in the priority queue.</summary>
    Task<IngestResultDto> TriggerCriticalAlertAsync(CriticalAlertRequestDto request);

    /// <summary>Enqueues <paramref name="count"/> normal readings (use with the queue pause switch to watch the backlog).</summary>
    Task<int> FloodStandardQueueAsync(int count);
}
