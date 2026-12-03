namespace SmartX.Api.Models;

/// <summary>The kinds of unique error states a device can be in (part of the HashSet key).</summary>
public enum AlertType
{
    PowerSpike,
    LowMoisture,
    OutOfRange,
    Disconnected
}
