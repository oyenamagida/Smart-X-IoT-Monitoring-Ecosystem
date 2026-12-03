namespace SmartX.Web.Models;

// Mirrors SmartX.Api.DTOs.TelemetryRangeDtos (Part 3).

public class TelemetryLogPageDto
{
    public Guid SensorId { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public double QueryMicroseconds { get; set; }
    public List<SensorReading> Items { get; set; } = new();
}

public class TelemetryBenchmarkResultDto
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
