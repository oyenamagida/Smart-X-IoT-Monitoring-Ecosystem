using SmartX.Api.Models;
using System.ComponentModel.DataAnnotations;
namespace SmartX.Api.DTOs;

public class CreateSensorDto
{

public string MacAddress {get; set;} = string.Empty;
public SensorCategory Category {get; set;}

[Required]
public  required DeploymentLocationDto Location { get; set; } 

public List<IFormFile> Attachments {get; set;} = new List<IFormFile>();

}