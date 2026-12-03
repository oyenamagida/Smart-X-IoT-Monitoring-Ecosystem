namespace SmartX.Api.Models;

public enum ActivityType
{
    Search,
    Command,
    Alert
}

/// <summary>
/// One entry of the activity log consumed by the predictive engine.
/// <see cref="Key"/> is the normalised event name used as a state in the transition map,
/// e.g. "ALERT:LowMoisture:A6:CF:..", "CMD:TurnOn:A6:CF:..", "SEARCH:pump a".
/// </summary>
public sealed class ActivityEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public ActivityType Type { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? MacAddress { get; set; }
}
