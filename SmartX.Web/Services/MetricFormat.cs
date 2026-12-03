using SmartX.Web.Models;

namespace SmartX.Web.Services;

public static class MetricFormat
{
    public static string Format(string metricName, string value)
    {
        if (bool.TryParse(value, out var on))
            return on ? "On" : "Off";

        return metricName.ToLowerInvariant() switch
        {
            "power_wattage" => $"{value} W",
            "soil_moisture" => $"{value} %",
            _ => value
        };
    }

    public static string Label(string metricName) => metricName.ToLowerInvariant() switch
    {
        "power_wattage" => "Power",
        "soil_moisture" => "Soil moisture",
        "pump_state" => "Pump",
        "valve_state" => "Valve",
        "relay_state" => "Relay",
        _ => metricName
    };

    /// <summary>Numeric view for sparklines (bools become 1/0).</summary>
    public static bool TryNumber(string value, out double number)
    {
        if (bool.TryParse(value, out var b))
        {
            number = b ? 1 : 0;
            return true;
        }
        return double.TryParse(value, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out number);
    }
}
