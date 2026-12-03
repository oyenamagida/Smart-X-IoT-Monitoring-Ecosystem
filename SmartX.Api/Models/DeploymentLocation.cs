namespace SmartX.Api.Models;

public sealed class DeploymentLocation
{

public string Name {get; set;} = string.Empty;
public Guid Id {get; set;} = Guid.NewGuid();

public Guid? ParentLocationId {get; set;}
public DeploymentLocation? ParentLocation{get; set;}

public ICollection<DeploymentLocation> Children {get; set;} 
= new List<DeploymentLocation>();

public ICollection<Sensor> Sensors {get; set;} 
= new List<Sensor>();

}
