namespace SmartX.Api.Models;

/// <summary>
/// Live state of one registered device. One instance per MAC lives inside the
/// <c>Dictionary&lt;string, DeviceState&gt;</c> held by <c>DeviceRegistry</c>.
/// Instances are only mutated inside the registry lock; everything handed out is a <see cref="Clone"/>.
/// </summary>
public sealed class DeviceState
{
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }

    /// <summary>Location names from the leaf up to the root, e.g. ["Sub-Zone A","Zone 1","Facility A"].</summary>
    public List<string> LocationPath { get; set; } = new();
    public string LocationName => LocationPath.Count > 0 ? LocationPath[0] : string.Empty;

    public DateTime RegisteredAt { get; set; }
    public SensorReading? LastReading { get; set; }

    /// <summary>Latest reading per metric name (case-insensitive).</summary>
    public Dictionary<string, SensorReading> LatestByMetric { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public DateTime? LastSeenUtc { get; set; }

    /// <summary>On/off state for actuators; null for non-actuators or when never reported.</summary>
    public bool? ActuatorState { get; set; }

    public AlertState AlertState { get; set; } = AlertState.Normal;

    public DeviceState Clone()
    {
        var copy = (DeviceState)MemberwiseClone();
        copy.LocationPath = new List<string>(LocationPath);
        copy.LatestByMetric = new Dictionary<string, SensorReading>(LatestByMetric, StringComparer.OrdinalIgnoreCase);
        return copy;
    }
}
