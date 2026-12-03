namespace SmartX.Web.Models;

// One axis of the configural (radar-style) glyph. NormalizedValue is
// 0.0–1.0 relative to that metric's expected/normal range so all axes can
// share one polygon regardless of the metric's real units.
public class EidMetricPoint
{
    public string MetricName { get; set; } = string.Empty;
    public double NormalizedValue { get; set; } // 0.0 (min) .. 1.0 (max)
    public double NormalMin { get; set; } = 0.35;
    public double NormalMax { get; set; } = 0.65;
    public bool IsReporting { get; set; } = true;
    public IReadOnlyList<double> RecentHistory { get; set; } = Array.Empty<double>();

    // Set when the API itself reports an active alert for this axis (authoritative, regardless of the display band).
    public bool IsAlerting { get; set; }

    public bool IsAbnormal => IsReporting && (IsAlerting || NormalizedValue < NormalMin || NormalizedValue > NormalMax);
}

public class SensorCoverageSummary
{
    public string MacAddress { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public List<EidMetricPoint> Metrics { get; set; } = new();
    public DateTime? LastSeen { get; set; }

    public bool IsFullyOffline => Metrics.Count > 0 && Metrics.All(m => !m.IsReporting);
    public bool HasAnomaly => Metrics.Any(m => m.IsAbnormal);
}
