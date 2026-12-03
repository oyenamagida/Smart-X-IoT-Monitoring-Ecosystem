namespace SmartX.Api.Models;

/// <summary>
/// A wireless link between two mesh nodes. Undirected: <see cref="NodeA"/>/<see cref="NodeB"/> order
/// carries no meaning, both directions are added to the adjacency list the graph is built from.
/// </summary>
public sealed class MeshEdge
{
    public string NodeA { get; init; } = string.Empty;
    public string NodeB { get; init; } = string.Empty;

    /// <summary>
    /// Power cost of this link; lower is better. Formula: Weight = Distance(NodeA, NodeB) / 10, where Distance is
    /// the Euclidean distance between the two nodes' seeded (X, Y) coordinates. This stands in for real-world
    /// transmit power: a farther hop needs a stronger (more power-hungry) radio signal to stay reliable, so cost
    /// rises with distance. Prim's MST therefore picks the physically shortest links first, which is exactly the
    /// "most power-efficient route" the brief asks for.
    /// </summary>
    public double Weight { get; init; }

    /// <summary>Signal strength in a dBm-like scale (higher = better); inversely related to <see cref="Weight"/>, shown to the user alongside the edge.</summary>
    public double SignalStrength { get; init; }
}
