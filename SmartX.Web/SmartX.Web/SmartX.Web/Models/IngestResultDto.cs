namespace SmartX.Web.Models;

// Body of the 202 returned by POST api/telemetry.
public class IngestResultDto
{
    public bool Accepted { get; set; }
    public Guid PacketId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public bool IsCritical { get; set; }
    public AlertType? CriticalReason { get; set; }
    public string Queue { get; set; } = "Standard";
    public DateTime ReceivedAt { get; set; }
}
