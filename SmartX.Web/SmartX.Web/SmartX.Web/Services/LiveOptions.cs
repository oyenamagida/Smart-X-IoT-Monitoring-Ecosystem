namespace SmartX.Web.Services;

// Bound from the "Live" section of appsettings.json.
public class LiveOptions
{
    public const string SectionName = "Live";

    /// <summary>Max rows kept in the live feed buffer.</summary>
    public int FeedCapacity { get; set; } = 200;

    /// <summary>Max points per timeline chart.</summary>
    public int TimelineMaxPoints { get; set; } = 300;

    /// <summary>Default look-back for the timeline chart.</summary>
    public int TimelineMinutes { get; set; } = 15;

    /// <summary>Points kept per device/metric for sparklines and the EID glyph.</summary>
    public int SparklinePoints { get; set; } = 30;

    public int SearchDebounceMs { get; set; } = 400;
    public int QueuePollSeconds { get; set; } = 3;

    // EID scaling. The API contract does not expose its thresholds, so the UI keeps its own display ranges
    // (see "Gaps found" in the README). Values are in the metric's own unit.
    public double PowerMaxWatts { get; set; } = 700;
    public double PowerCriticalWatts { get; set; } = 500;
    public double MoistureCriticalPercent { get; set; } = 20;
}
