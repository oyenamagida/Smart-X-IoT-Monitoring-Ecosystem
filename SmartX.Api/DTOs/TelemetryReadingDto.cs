using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public class TelemetryReadingDto
{

public string MacAddress {get; set;} = string.Empty;
public TelemetryValueType ValueType { get; set; }
public string MetricName { get; set; } = string.Empty;
public string Value {get; set;} = string.Empty;


}