using SmartX.Api.DTOs;

namespace SmartX.Api.Services;

public interface ICommandService
{
    /// <summary>Applies a manual override and pushes it on the undo stack. Throws ArgumentException for bad input.</summary>
    Task<CommandResponseDto> IssueAsync(CommandRequestDto request);

    /// <summary>Pops the latest command and restores the previous actuator state(s). Throws InvalidOperationException if nothing to undo.</summary>
    Task<CommandResponseDto> UndoAsync();

    Task<IReadOnlyList<CommandResponseDto>> GetHistoryAsync();
}
