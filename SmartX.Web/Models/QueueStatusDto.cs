namespace SmartX.Web.Models;

public class QueueStatusDto
{
    public int StandardDepth { get; set; }
    public int PriorityDepth { get; set; }
    public long TotalEnqueued { get; set; }
    public long TotalProcessed { get; set; }
    public long PriorityProcessed { get; set; }
    public bool Paused { get; set; }
}
