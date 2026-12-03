using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ITelemetryService
{
    /// <summary>Validates the packet and enqueues it (priority queue when critical). Does not process it.</summary>
    Task<IngestResultDto> IngestAsync(TelemetryReadingDto dto);

    /// <summary>Synchronous bulk load used by the seeder: processes each value immediately (no queue).</summary>
    Task<List<SensorReading>> IngestBatchAsync(Guid sensorId, TelemetryBatch<string> batch, TelemetryValueType valueType, string metricName);

    Task<PowerComparisonResult> GetLoadComparisonAsync(Guid sensor1, Guid sensor2);

    Task<IReadOnlyList<SensorReading>> GetHistoryAsync(Guid sensorId);

    /// <summary>Timestamp-ordered history from the SortedDictionary; null when the sensor is unknown.</summary>
    Task<IReadOnlyList<SensorReading>?> GetTimelineAsync(Guid sensorId, DateTime? from, DateTime? to, string? metric);

    QueueStatusDto GetQueueStatus();
    void SetQueuePaused(bool paused);

    /// <summary>AVL tree range query ("all readings for this sensor between from and to"); null when the sensor is unknown.</summary>
    Task<TelemetryRangeResultDto?> GetRangeAsync(Guid sensorId, DateTime from, DateTime to, string? metric);

    /// <summary>Paged, newest-first historical log for the Part 3 topology page; null when the sensor is unknown.</summary>
    Task<TelemetryLogPageDto?> GetLogAsync(Guid sensorId, DateTime? from, DateTime? to, string? metric, int page, int pageSize);

    /// <summary>Times the AVL range query against a linear scan of the same data; null when the sensor is unknown.</summary>
    Task<TelemetryBenchmarkResultDto?> GetBenchmarkAsync(Guid sensorId, DateTime from, DateTime to, string? metric);
}
