namespace SmartX.Web.Models;

// Mirrors the enums in API_CONTRACT.md. They travel as strings in JSON.

public enum AlertState
{
    Normal,
    Critical,
    Disconnected
}

public enum AlertType
{
    PowerSpike,
    LowMoisture,
    OutOfRange,
    Disconnected
}

public enum CommandType
{
    TurnOn,
    TurnOff,
    Toggle,
    ShutAll
}

public enum SuggestedActionKind
{
    Command,
    Search
}

public enum InsightSeverity
{
    Info,
    Warning,
    Critical
}
