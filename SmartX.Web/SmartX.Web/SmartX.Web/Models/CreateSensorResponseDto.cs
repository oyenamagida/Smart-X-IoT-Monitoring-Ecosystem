namespace SmartX.Web.Models;

public class CreateSensorResponseDto
{
    public Guid Id { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public SensorCategory Category { get; set; }
    public DateTime RegisteredAt { get; set; }

    public DeploymentLocationDto? Location { get; set; }

    public List<AttachmentResponseDto> Attachments { get; set; } = new List<AttachmentResponseDto>();
}
