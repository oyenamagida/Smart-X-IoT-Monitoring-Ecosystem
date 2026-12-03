using SmartX.Web.Models;

namespace SmartX.Web.Services;

public interface ITelemetryApiClient
{
    Task<ApiResult<IngestResultDto>> IngestAsync(TelemetryReadingDto dto);
    Task<PowerComparisonResult?> GetDetailedComparisonAsync(Guid sensor1, Guid sensor2);
    Task<IReadOnlyList<SensorReading>> GetHistoryAsync(Guid sensorId);

    /// <summary>GET api/telemetry/{sensorId}/timeline: timestamp-ascending readings, optionally bounded. Null when the sensor is unknown (404).</summary>
    Task<IReadOnlyList<SensorReading>?> GetTimelineAsync(Guid sensorId, DateTime? fromUtc = null, DateTime? toUtc = null,
        string? metric = null, CancellationToken ct = default);

    Task<QueueStatusDto> GetQueueStatusAsync(CancellationToken ct = default);

    /// <summary>GET api/telemetry/{sensorId}/log (Part 3): a paged, newest-first page of history. Null when the sensor is unknown (404).</summary>
    Task<TelemetryLogPageDto?> GetLogAsync(Guid sensorId, DateTime? fromUtc, DateTime? toUtc, string? metric,
        int page, int pageSize, CancellationToken ct = default);

    /// <summary>GET api/telemetry/{sensorId}/benchmark (Part 3): AVL range query vs. linear scan, both timed. Null when the sensor is unknown (404).</summary>
    Task<TelemetryBenchmarkResultDto?> GetBenchmarkAsync(Guid sensorId, DateTime fromUtc, DateTime toUtc, string? metric,
        CancellationToken ct = default);
}
