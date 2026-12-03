using SmartX.Api.Models;

namespace SmartX.Api.Services;

/// <summary>
/// Holds the seeded mesh topology (nodes and edges). Singleton: the topology is set once at startup by the
/// seeder and never changes afterwards -- only a node's online/down status changes, and that is derived live
/// from the Part 2 disconnected set (see <c>MeshService</c>), not stored here.
/// </summary>
public interface IMeshGraphStore
{
    void Seed(IEnumerable<MeshNode> nodes, IEnumerable<MeshEdge> edges, string gatewayMac);

    IReadOnlyList<MeshNode> GetNodes();
    IReadOnlyList<MeshEdge> GetEdges();
    MeshNode? GetNode(string mac);
    string GatewayMac { get; }

    /// <summary>Builds the pure <see cref="Graph"/> (adjacency list) algorithms run against.</summary>
    Graph BuildGraph();
}
