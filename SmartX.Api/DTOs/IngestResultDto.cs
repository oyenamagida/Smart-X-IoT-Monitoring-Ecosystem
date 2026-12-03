using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

/// <summary>Response of POST api/telemetry (202 Accepted): the packet was queued, not yet processed.</summary>
public class IngestResultDto
{
    public bool Accepted { get; set; }
    public Guid PacketId { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public bool IsCritical { get; set; }
    public AlertType? CriticalReason { get; set; }

    /// <summary>"Priority" or "Standard".</summary>
    public string Queue { get; set; } = "Standard";
    public DateTime ReceivedAt { get; set; }
}
