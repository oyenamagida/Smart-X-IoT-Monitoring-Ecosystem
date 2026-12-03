using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

/// <summary>Result of a tree range query: "all readings for this sensor between from and to".</summary>
public sealed class TelemetryRangeResultDto
{
    public Guid SensorId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? Metric { get; set; }
    public int Count { get; set; }
    public double QueryMicroseconds { get; set; }
    public IReadOnlyList<SensorReading> Readings { get; set; } = Array.Empty<SensorReading>();
}

/// <summary>One page of a sensor's historical log, newest-aware paging over the range-query result.</summary>
public sealed class TelemetryLogPageDto
{
    public Guid SensorId { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public double QueryMicroseconds { get; set; }
    public IReadOnlyList<SensorReading> Items { get; set; } = Array.Empty<SensorReading>();
}

/// <summary>AVL range query vs. a linear scan of the equivalent list, same inputs, both timed.</summary>
public sealed class TelemetryBenchmarkResultDto
{
    public Guid SensorId { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public string? Metric { get; set; }
    public int MatchCount { get; set; }
    public int TotalReadingsForSensor { get; set; }
    public int TreeHeight { get; set; }
    public double TreeElapsedMicroseconds { get; set; }
    public double LinearScanElapsedMicroseconds { get; set; }
}
