namespace SmartX.Api.Models;

public sealed class Sensor
{

public Guid Id {get; set;} = Guid.NewGuid();
public string MacAddress {get; set;} = string.Empty;
public SensorCategory Category { get; set; }

//foreign key 
public Guid LocationId{get; set;}
public DeploymentLocation Location { get; set; } = null!;

public DateTime RegisteredAt {get; set;} = DateTime.UtcNow;
public ICollection<SensorAttachment> Attachments{get; set;} 
= new List<SensorAttachment>();

}