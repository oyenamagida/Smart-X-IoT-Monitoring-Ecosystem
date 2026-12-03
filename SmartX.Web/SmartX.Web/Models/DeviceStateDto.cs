namespace SmartX.Web.Models;

public class DeviceStateDto
{
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public string Location { get; set; } = string.Empty;
    public List<string> LocationPath { get; set; } = new();
    public DateTime RegisteredAt { get; set; }
    public DateTime? LastSeen { get; set; }
    public bool? ActuatorState { get; set; }
    public AlertState AlertState { get; set; }
    public List<AlertType> ActiveAlerts { get; set; } = new();
    public SensorReading? LastReading { get; set; }
    public Dictionary<string, string> LatestMetrics { get; set; } = new();

    public bool IsActuator => Category == SensorCategory.Actuator;

    public DeviceStateDto Clone()
    {
        var copy = (DeviceStateDto)MemberwiseClone();
        copy.LocationPath = new List<string>(LocationPath);
        copy.ActiveAlerts = new List<AlertType>(ActiveAlerts);
        copy.LatestMetrics = new Dictionary<string, string>(LatestMetrics);
        return copy;
    }
}

// Query-string filters of GET api/devices. All optional.
public class DeviceQuery
{
    public string? Search { get; set; }
    public SensorCategory? Category { get; set; }
    public AlertState? AlertState { get; set; }

    public bool IsEmpty => string.IsNullOrWhiteSpace(Search) && Category is null && AlertState is null;
}
