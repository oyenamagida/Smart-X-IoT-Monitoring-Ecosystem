namespace SmartX.Api.DTOs;

public class DeploymentLocationDto
{

public string Name {get; set;} = string.Empty;
public DeploymentLocationDto? ParentLocation{get; set;}

}