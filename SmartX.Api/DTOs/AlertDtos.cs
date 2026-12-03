using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public class ActiveAlertDto
{
    public string Key { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public AlertType AlertType { get; set; }
}

public class ActiveAlertsResponseDto
{
    public int Count { get; set; }
    public List<ActiveAlertDto> Alerts { get; set; } = new();
}
