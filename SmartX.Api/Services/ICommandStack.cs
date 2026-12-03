using SmartX.Api.Models;

namespace SmartX.Api.Services;

public interface ICommandStack
{
    void Push(Command command);

    /// <summary>Pops the most recent not-yet-undone command, or false when there is nothing to undo.</summary>
    bool TryPop(out Command command);

    int UndoDepth { get; }

    /// <summary>All commands ever issued, oldest first.</summary>
    IReadOnlyList<Command> GetHistory();
}
