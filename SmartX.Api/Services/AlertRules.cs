using SmartX.Api.Configuration;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Decides whether a reading is critical. The same rules route a packet to the priority queue
/// (at ingest time) and later raise the alert (in the processor), so they live in one place.
/// </summary>
public static class AlertRules
{
    /// <summary>Returns the critical condition for this reading, or null when it is normal.</summary>
    public static AlertType? Evaluate(SmartXOptions o, SensorCategory category, string metricName,
        TelemetryValueType valueType, string rawValue)
    {
        if (valueType == TelemetryValueType.Bool)
            return null;

        var value = TelemetryParser.ToDouble(valueType, rawValue);

        if (MetricNames.Is(metricName, MetricNames.PowerWattage))
        {
            if (value < 0) return AlertType.OutOfRange;            // negative wattage = faulty meter
            if (value > o.PowerSpikeWatts) return AlertType.PowerSpike;
        }
        else if (MetricNames.Is(metricName, MetricNames.SoilMoisture))
        {
            if (value < 0 || value > 100) return AlertType.OutOfRange; // impossible percentage = faulty probe
            if (value < o.LowMoisturePercent) return AlertType.LowMoisture;
        }

        return null;
    }

    /// <summary>Priority number for the PriorityQueue (lower is served first).</summary>
    public static int Priority(AlertType type) => type switch
    {
        AlertType.PowerSpike => 0,
        AlertType.OutOfRange => 1,
        AlertType.LowMoisture => 2,
        _ => 3
    };

    public static string Key(string mac, AlertType type) => $"{mac.ToUpperInvariant()}|{type}";
}
