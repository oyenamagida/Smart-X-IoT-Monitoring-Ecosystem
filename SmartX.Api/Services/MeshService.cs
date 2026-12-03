using SmartX.Api.DTOs;
using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Assembles mesh topology/traversal/MST results for the controller. A sensor-role mesh node's online/down
/// status is never stored by this feature: it is read straight from <see cref="IActiveAlertStore"/> (the same
/// HashSet the Part 2 disconnect monitor uses), so the mesh view and the Part 1/2 device view can never disagree.
/// The gateway is not a registered device and is always treated as Online.
/// </summary>
public sealed class MeshService : IMeshService
{
    private readonly IMeshGraphStore _store;
    private readonly IActiveAlertStore _alerts;
    private readonly IDeviceRegistry _registry;
    private readonly IActivityLog _log;
    private readonly IRealtimeNotifier _notifier;

    public MeshService(IMeshGraphStore store, IActiveAlertStore alerts, IDeviceRegistry registry,
        IActivityLog log, IRealtimeNotifier notifier)
    {
        _store = store;
        _alerts = alerts;
        _registry = registry;
        _log = log;
        _notifier = notifier;
    }

    private bool IsDown(string mac) =>
        !string.Equals(mac, _store.GatewayMac, StringComparison.OrdinalIgnoreCase) &&
        _alerts.IsActive(mac, AlertType.Disconnected);

    private HashSet<string> GetDownMacs() =>
        new(_store.GetNodes().Where(n => IsDown(n.Mac)).Select(n => n.Mac), StringComparer.OrdinalIgnoreCase);

    public MeshTopologyDto GetTopology()
    {
        var nodes = _store.GetNodes();
        var edges = _store.GetEdges();

        return new MeshTopologyDto
        {
            GatewayMac = _store.GatewayMac,
            Nodes = nodes.Select(n => new MeshNodeDto
            {
                Mac = n.Mac,
                Name = n.Name,
                Role = n.Role,
                Status = IsDown(n.Mac) ? MeshNodeStatus.Down : MeshNodeStatus.Online,
                X = n.X,
                Y = n.Y
            }).ToList(),
            Edges = edges.Select(e => new MeshEdgeDto
            {
                FromMac = e.NodeA, ToMac = e.NodeB, Weight = e.Weight, SignalStrength = e.SignalStrength
            }).ToList()
        };
    }

    public MeshConnectedResultDto GetConnected(string? startMac)
    {
        var start = string.IsNullOrWhiteSpace(startMac) ? _store.GatewayMac : startMac;
        var down = GetDownMacs();
        var graph = _store.BuildGraph();

        var (reachable, _) = graph.BreadthFirstSearch(start, down);
        var allMacs = _store.GetNodes().Select(n => n.Mac).ToList();

        var unreachable = allMacs
            .Where(m => !down.Contains(m) && !reachable.Contains(m))
            .ToList();

        return new MeshConnectedResultDto
        {
            StartMac = start,
            Connected = reachable.ToList(),
            Down = down.ToList(),
            Unreachable = unreachable
        };
    }

    public MeshMstResultDto GetMst()
    {
        var down = GetDownMacs();
        var graph = _store.BuildGraph();
        var (edges, totalWeight, _, unreachable) = graph.ComputeMinimumSpanningTree(_store.GatewayMac, down);

        return new MeshMstResultDto
        {
            RootMac = _store.GatewayMac,
            Edges = edges.Select(e => new MeshMstEdgeDto { FromMac = e.From, ToMac = e.To, Weight = e.Weight }).ToList(),
            TotalWeight = totalWeight,
            UnreachableMacs = unreachable
        };
    }

    public MeshRouteResultDto GetRoute(string mac)
    {
        var node = _store.GetNode(mac) ?? throw new ArgumentException($"No mesh node with MAC {mac}.");
        var down = GetDownMacs();
        var isDown = down.Contains(node.Mac);

        var result = new MeshRouteResultDto { Mac = node.Mac, Status = isDown ? MeshNodeStatus.Down : MeshNodeStatus.Online };

        if (isDown)
        {
            result.Message = "This node is currently down; it cannot route telemetry until it recovers.";
            return result;
        }

        var graph = _store.BuildGraph();
        var (mstEdges, _, mstReached, _) = graph.ComputeMinimumSpanningTree(_store.GatewayMac, down);

        if (mstReached.Contains(node.Mac))
        {
            var mstGraph = Graph.FromEdges(mstEdges);
            var primary = mstGraph.FindPath(node.Mac, _store.GatewayMac);
            if (primary != null)
            {
                result.PrimaryAvailable = true;
                result.PrimaryHops = primary.Value.Path;
                result.PrimaryHopCount = primary.Value.Path.Count - 1;
                result.PrimaryCost = primary.Value.Cost;
                return result;
            }
        }

        // Node is online but isolated from the current MST (some other node's failure cut it off):
        // fall back to a BFS path over the full graph that still avoids down nodes.
        var alternative = graph.FindPath(node.Mac, _store.GatewayMac, down);
        if (alternative != null)
        {
            result.UsedAlternative = true;
            result.AlternativeHops = alternative.Value.Path;
            result.AlternativeHopCount = alternative.Value.Path.Count - 1;
            result.AlternativeCost = alternative.Value.Cost;
            result.Message = "Primary MST route unavailable; showing an alternative route that avoids down nodes.";
        }
        else
        {
            result.Message = "No route to the gateway exists while the current nodes are down.";
        }

        return result;
    }

    public async Task<MeshNodeActionResultDto> FailNodeAsync(string mac)
    {
        var node = _store.GetNode(mac) ?? throw new ArgumentException($"No mesh node with MAC {mac}.");
        if (node.Role == MeshNodeRole.Gateway)
            throw new ArgumentException("The gateway cannot be failed.");
        if (!_registry.TryGet(node.Mac, out var device))
            throw new ArgumentException($"Mesh node {mac} is not a registered device.");

        var now = DateTime.UtcNow;
        if (_alerts.TryRaise(device.MacAddress, AlertType.Disconnected))
        {
            _registry.Update(device.MacAddress, d => d.AlertState = AlertState.Disconnected);

            _log.Record(new ActivityEvent
            {
                Timestamp = now, Type = ActivityType.Alert, MacAddress = device.MacAddress,
                Key = ActivityKeys.Alert(AlertType.Disconnected, device.MacAddress),
                Description = $"Mesh: node failed (demo) - {device.LocationName}"
            });

            await _notifier.DeviceDisconnectedAsync(new DeviceConnectionEventDto
                { MacAddress = device.MacAddress, Connected = false, Timestamp = now, LastSeen = device.LastSeenUtc });
            await _notifier.AlertRaisedAsync(new AlertEventDto
            {
                MacAddress = device.MacAddress, AlertType = AlertType.Disconnected, Timestamp = now,
                Message = $"Node {device.MacAddress} failed via the topology demo controls."
            });
        }

        await _notifier.TopologyChangedAsync(new TopologyChangedEventDto
            { MacAddress = node.Mac, Status = MeshNodeStatus.Down, Timestamp = now });

        return new MeshNodeActionResultDto { Mac = node.Mac, Status = MeshNodeStatus.Down };
    }

    public async Task<MeshNodeActionResultDto> RecoverNodeAsync(string mac)
    {
        var node = _store.GetNode(mac) ?? throw new ArgumentException($"No mesh node with MAC {mac}.");
        if (node.Role == MeshNodeRole.Gateway)
            throw new ArgumentException("The gateway cannot be recovered; it is never down.");
        if (!_registry.TryGet(node.Mac, out var device))
            throw new ArgumentException($"Mesh node {mac} is not a registered device.");

        var now = DateTime.UtcNow;
        if (_alerts.Clear(device.MacAddress, AlertType.Disconnected))
        {
            _registry.Update(device.MacAddress, d => { d.AlertState = AlertState.Normal; d.LastSeenUtc = now; });

            await _notifier.DeviceConnectedAsync(new DeviceConnectionEventDto
                { MacAddress = device.MacAddress, Connected = true, Timestamp = now, LastSeen = now });
            await _notifier.AlertClearedAsync(new AlertEventDto
            {
                MacAddress = device.MacAddress, AlertType = AlertType.Disconnected, Timestamp = now,
                Message = $"Node {device.MacAddress} recovered via the topology demo controls."
            });
        }

        await _notifier.TopologyChangedAsync(new TopologyChangedEventDto
            { MacAddress = node.Mac, Status = MeshNodeStatus.Online, Timestamp = now });

        return new MeshNodeActionResultDto { Mac = node.Mac, Status = MeshNodeStatus.Online };
    }
}
