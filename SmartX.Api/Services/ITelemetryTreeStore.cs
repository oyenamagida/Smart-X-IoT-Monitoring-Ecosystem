using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// One AVL tree per sensor, keyed by timestamp, used for fast historical range queries ("all moisture readings
/// for Node A between 14:00 and 16:00"). Singleton: like <see cref="ITimelineStore"/>, it owns the trees.
/// </summary>
public interface ITelemetryTreeStore
{
    /// <summary>Indexes a reading into its sensor's tree. Called from the same place every reading is already stored (<see cref="TelemetryProcessor"/>), so both the live ingest path and the seeder populate the trees.</summary>
    void Insert(SensorReading reading);

    /// <summary>Ascending-timestamp range query via the AVL tree, optionally filtered to one metric.</summary>
    TelemetryRangeResultDto RangeQuery(Guid sensorId, DateTime from, DateTime to, string? metric);

    /// <summary>A page of the sensor's history within an optional time range, newest-first.</summary>
    TelemetryLogPageDto GetLogPage(Guid sensorId, DateTime? from, DateTime? to, string? metric, int page, int pageSize);

    /// <summary>Times the same range query against the tree and against a linear scan of the equivalent list.</summary>
    TelemetryBenchmarkResultDto Benchmark(Guid sensorId, DateTime from, DateTime to, string? metric);
}
