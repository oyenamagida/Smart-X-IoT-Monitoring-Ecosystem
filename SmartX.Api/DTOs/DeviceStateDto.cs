using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public class DeviceStateDto
{
    public Guid SensorId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public string Location { get; set; } = string.Empty;

    /// <summary>Leaf first: ["Sub-Zone A","Zone 1","Facility A"].</summary>
    public List<string> LocationPath { get; set; } = new();
    public DateTime RegisteredAt { get; set; }
    public DateTime? LastSeen { get; set; }
    public bool? ActuatorState { get; set; }
    public AlertState AlertState { get; set; }
    public List<AlertType> ActiveAlerts { get; set; } = new();
    public SensorReading? LastReading { get; set; }
    public Dictionary<string, string> LatestMetrics { get; set; } = new();
}
