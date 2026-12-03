namespace SmartX.Api.Configuration;

/// <summary>
/// Tunable thresholds for the Part 2 real-time engine. Bound from the "SmartX" section of appsettings.json,
/// the defaults below are used when a value is missing.
/// </summary>
public sealed class SmartXOptions
{
    public const string SectionName = "SmartX";

    /// <summary>Wattage strictly above this value is a critical power spike.</summary>
    public double PowerSpikeWatts { get; set; } = 500;

    /// <summary>Soil moisture (percent) strictly below this value is critical.</summary>
    public double LowMoisturePercent { get; set; } = 20;

    /// <summary>Wattage above this fraction of the spike threshold raises a (non-critical) warning insight.</summary>
    public double PowerWarningFraction { get; set; } = 0.85;

    /// <summary>Moisture below this value (but above the critical one) raises a warning insight.</summary>
    public double MoistureWarningPercent { get; set; } = 30;

    /// <summary>A node with no reading for this many seconds is marked disconnected.</summary>
    public int DisconnectAfterSeconds { get; set; } = 30;

    /// <summary>How often the disconnect monitor scans the device dictionary.</summary>
    public int DisconnectScanIntervalSeconds { get; set; } = 5;

    /// <summary>Time window used by the pattern engine: B "follows" A when it happens within this many seconds.</summary>
    public int PatternWindowSeconds { get; set; } = 60;

    /// <summary>Minimum number of observations before a pattern may produce a suggestion.</summary>
    public int PatternMinSupport { get; set; } = 2;

    /// <summary>Minimum confidence (0..1) before a pattern may produce a suggestion.</summary>
    public double PatternMinConfidence { get; set; } = 0.3;
}

/// <summary>Settings of the hosted HTTP simulator (<c>Services/TelemetrySimulatorService.cs</c>).</summary>
public sealed class SimulatorOptions
{
    public const string SectionName = "Simulator";

    public bool Enabled { get; set; } = true;

    /// <summary>Base URL the simulator POSTs to. Empty = use the API's own listening address.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    public int IntervalSeconds { get; set; } = 3;
    public double AnomalyChance { get; set; } = 0.01;
    public int SilentForSeconds { get; set; } = 45;
    public int SilentEverySeconds { get; set; } = 120;
}

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}
