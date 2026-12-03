using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class CommandStack : ICommandStack
{
    // WHY Stack<Command>: undo is last-in-first-out. The command issued most recently is the first one to be
    // reversed, which is exactly Push (issue) and Pop (undo).
    private readonly Stack<Command> _undoStack = new();

    // Full audit trail (the stack loses a command once it is undone).
    private readonly List<Command> _history = new();
    private readonly object _lock = new();

    public void Push(Command command)
    {
        lock (_lock)
        {
            _undoStack.Push(command);
            _history.Add(command);
        }
    }

    public bool TryPop(out Command command)
    {
        lock (_lock)
            return _undoStack.TryPop(out command!);
    }

    public int UndoDepth
    {
        get { lock (_lock) return _undoStack.Count; }
    }

    public IReadOnlyList<Command> GetHistory()
    {
        lock (_lock)
            return _history.ToList();
    }
}
