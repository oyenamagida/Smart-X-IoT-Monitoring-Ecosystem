using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public class DeviceQueryDto
{
    public SensorCategory? Category { get; set; }
    public AlertState? AlertState { get; set; }

    /// <summary>Free text, matches MAC, any location name in the path, or a reported metric name.</summary>
    public string? Search { get; set; }
}
