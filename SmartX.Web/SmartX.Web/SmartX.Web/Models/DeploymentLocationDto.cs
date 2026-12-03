namespace SmartX.Web.Models;

public class DeploymentLocationDto
{
    public string Name { get; set; } = string.Empty;
    public DeploymentLocationDto? ParentLocation { get; set; }
}
