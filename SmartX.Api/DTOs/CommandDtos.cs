using SmartX.Api.Models;

namespace SmartX.Api.DTOs;

public class CommandRequestDto
{
    public CommandType Type { get; set; }

    /// <summary>Required for TurnOn / TurnOff / Toggle; ignored for ShutAll.</summary>
    public string? MacAddress { get; set; }
}

public class CommandResponseDto
{
    public Guid Id { get; set; }
    public CommandType Type { get; set; }
    public string? TargetMac { get; set; }
    public Dictionary<string, bool> PreviousStates { get; set; } = new();
    public Dictionary<string, bool> NewStates { get; set; } = new();
    public DateTime IssuedAt { get; set; }
    public DateTime? UndoneAt { get; set; }
    public bool IsUndone { get; set; }
}
