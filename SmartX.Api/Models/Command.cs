namespace SmartX.Api.Models;

public enum CommandType
{
    TurnOn,
    TurnOff,
    Toggle,
    /// <summary>Bulk command: switch every actuator off. Undo restores each prior state.</summary>
    ShutAll
}

/// <summary>
/// A manual override. Pushed onto the <c>Stack&lt;Command&gt;</c> in <c>CommandStack</c>.
/// Previous/new state are kept per MAC so a bulk command is still one undoable unit.
/// </summary>
public sealed class Command
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Target MAC address; null for bulk commands.</summary>
    public string? TargetMac { get; set; }
    public Guid? TargetSensorId { get; set; }

    public CommandType Type { get; set; }

    /// <summary>MAC -> actuator state before the command (what undo restores).</summary>
    public Dictionary<string, bool> PreviousStates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>MAC -> actuator state after the command.</summary>
    public Dictionary<string, bool> NewStates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UndoneAt { get; set; }
}
