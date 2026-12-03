using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

public class CommandService : ICommandService
{
    // Commands change shared actuator state and the shared stack, so issue/undo are serialised
    // (this service is scoped, hence the static lock).
    private static readonly object Gate = new();

    private readonly ICommandStack _stack;
    private readonly IDeviceRegistry _registry;
    private readonly IActivityLog _log;
    private readonly IRealtimeNotifier _notifier;

    public CommandService(ICommandStack stack, IDeviceRegistry registry, IActivityLog log, IRealtimeNotifier notifier)
    {
        _stack = stack;
        _registry = registry;
        _log = log;
        _notifier = notifier;
    }

    public async Task<CommandResponseDto> IssueAsync(CommandRequestDto request)
    {
        Command command;

        lock (Gate)
        {
            command = Build(request);

            foreach (var (mac, state) in command.NewStates)
                _registry.Update(mac, d => d.ActuatorState = state);

            _stack.Push(command);   // Stack<Command>: most recent command sits on top, ready for undo
        }

        _log.Record(new ActivityEvent
        {
            Type = ActivityType.Command,
            MacAddress = command.TargetMac,
            Key = ActivityKeys.Command(command.Type, command.TargetMac),
            Description = Describe(command)
        });

        var dto = ToDto(command);
        await _notifier.CommandExecutedAsync(dto);
        return dto;
    }

    public async Task<CommandResponseDto> UndoAsync()
    {
        Command command;

        lock (Gate)
        {
            if (!_stack.TryPop(out command))
                throw new InvalidOperationException("There is no command to undo.");

            // Apply the inverse: put every touched actuator back to its previous state.
            foreach (var (mac, state) in command.PreviousStates)
                _registry.Update(mac, d => d.ActuatorState = state);

            command.UndoneAt = DateTime.UtcNow;
        }

        var dto = ToDto(command);
        await _notifier.CommandUndoneAsync(dto);
        return dto;
    }

    public Task<IReadOnlyList<CommandResponseDto>> GetHistoryAsync()
    {
        IReadOnlyList<CommandResponseDto> history = _stack.GetHistory().Select(ToDto).ToList();
        return Task.FromResult(history);
    }

    private Command Build(CommandRequestDto request)
    {
        var command = new Command { Type = request.Type, IssuedAt = DateTime.UtcNow };

        if (request.Type == CommandType.ShutAll)
        {
            var actuators = _registry.GetAll().Where(d => d.Category == SensorCategory.Actuator).ToList();
            if (actuators.Count == 0)
                throw new ArgumentException("No actuators are registered.");

            // One command, many devices: undo restores every prior state.
            foreach (var a in actuators)
            {
                command.PreviousStates[a.MacAddress] = a.ActuatorState ?? false;
                command.NewStates[a.MacAddress] = false;
            }
            return command;
        }

        if (string.IsNullOrWhiteSpace(request.MacAddress))
            throw new ArgumentException("MacAddress is required for this command.");

        if (!_registry.TryGet(request.MacAddress, out var device))
            throw new ArgumentException($"No device registered with MAC address {request.MacAddress}.");

        if (device.Category != SensorCategory.Actuator)
            throw new ArgumentException("Manual overrides can only target actuator devices.");

        var previous = device.ActuatorState ?? false;
        var next = request.Type switch
        {
            CommandType.TurnOn => true,
            CommandType.TurnOff => false,
            CommandType.Toggle => !previous,
            _ => throw new ArgumentException("Unsupported command type.")
        };

        command.TargetMac = device.MacAddress;
        command.TargetSensorId = device.SensorId;
        command.PreviousStates[device.MacAddress] = previous;
        command.NewStates[device.MacAddress] = next;
        return command;
    }

    private string Describe(Command c)
    {
        if (c.Type == CommandType.ShutAll)
            return "Shut all actuators";

        var name = _registry.TryGet(c.TargetMac!, out var d) ? d.LocationName : c.TargetMac!;
        var verb = c.Type switch { CommandType.TurnOn => "Turn on", CommandType.TurnOff => "Turn off", _ => "Toggle" };
        return $"{verb} {name}";
    }

    private static CommandResponseDto ToDto(Command c) => new()
    {
        Id = c.Id,
        Type = c.Type,
        TargetMac = c.TargetMac,
        PreviousStates = new Dictionary<string, bool>(c.PreviousStates),
        NewStates = new Dictionary<string, bool>(c.NewStates),
        IssuedAt = c.IssuedAt,
        UndoneAt = c.UndoneAt,
        IsUndone = c.UndoneAt != null
    };
}
