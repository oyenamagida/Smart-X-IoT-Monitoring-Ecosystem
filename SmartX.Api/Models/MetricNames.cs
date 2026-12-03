namespace SmartX.Api.Models;

/// <summary>
/// Canonical (standardised) metric names. Comparisons are case-insensitive.
/// Actuators may use any *_state name (pump_state, valve_state, relay_state): an actuator is
/// recognised by its category plus a Bool value type, not by the exact name.
/// </summary>
public static class MetricNames
{
    public const string PowerWattage = "power_wattage";
    public const string SoilMoisture = "soil_moisture";
    public const string ValveState = "valve_state";
    public const string PumpState = "pump_state";
    public const string RelayState = "relay_state";

    public static bool Is(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
}
