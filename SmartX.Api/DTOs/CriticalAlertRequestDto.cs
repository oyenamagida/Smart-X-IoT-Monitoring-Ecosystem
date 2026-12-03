using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

/// <summary>Body of POST api/simulation/critical-alert. Everything is optional.</summary>
public class CriticalAlertRequestDto
{
    /// <summary>PowerSpike (default), LowMoisture or OutOfRange.</summary>
    public AlertType Kind { get; set; } = AlertType.PowerSpike;

    /// <summary>Target device; defaults to the first device of the matching category.</summary>
    public string? MacAddress { get; set; }
}
