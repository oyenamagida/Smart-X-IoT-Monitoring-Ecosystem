namespace SmartX.Web.Models;

public enum FeedKind
{
    Reading,
    Critical,
    AlertCleared,
    Disconnected,
    Connected,
    Command,
    Undo
}

// One row of the live feed buffer (client-side only, capped).
public class LiveFeedItem
{
    public DateTime Time { get; set; }
    public FeedKind Kind { get; set; }
    public string MacAddress { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
}
