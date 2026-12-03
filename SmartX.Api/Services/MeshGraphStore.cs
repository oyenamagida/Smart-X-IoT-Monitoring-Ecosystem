using SmartX.Api.Models;

namespace SmartX.Api.Services;

public sealed class MeshGraphStore : IMeshGraphStore
{
    private readonly object _lock = new();
    private List<MeshNode> _nodes = new();
    private List<MeshEdge> _edges = new();

    public string GatewayMac { get; private set; } = string.Empty;

    public void Seed(IEnumerable<MeshNode> nodes, IEnumerable<MeshEdge> edges, string gatewayMac)
    {
        lock (_lock)
        {
            _nodes = nodes.ToList();
            _edges = edges.ToList();
            GatewayMac = gatewayMac;
        }
    }

    public IReadOnlyList<MeshNode> GetNodes()
    {
        lock (_lock)
            return _nodes.ToList();
    }

    public IReadOnlyList<MeshEdge> GetEdges()
    {
        lock (_lock)
            return _edges.ToList();
    }

    public MeshNode? GetNode(string mac)
    {
        lock (_lock)
            return _nodes.FirstOrDefault(n => string.Equals(n.Mac, mac, StringComparison.OrdinalIgnoreCase));
    }

    public Graph BuildGraph()
    {
        var graph = new Graph();

        lock (_lock)
        {
            foreach (var node in _nodes)
                graph.AddNode(node.Mac);

            foreach (var edge in _edges)
                graph.AddEdge(edge.NodeA, edge.NodeB, edge.Weight);
        }

        return graph;
    }
}
