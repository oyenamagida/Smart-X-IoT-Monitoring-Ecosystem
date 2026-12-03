namespace SmartX.Api.Services;

/// <summary>
/// A weighted, undirected graph, written from scratch with an adjacency list
/// (<c>Dictionary&lt;string, List&lt;Edge&gt;&gt;</c>). Vertices are mesh node identifiers (MAC addresses);
/// edges are wireless links. This one class also carries the required graph algorithms, since in the mesh
/// feature they all operate directly on this adjacency list: breadth-first and depth-first search (for
/// "which devices are reachable / down / unreachable"), and Prim's minimum-spanning-tree (for "most
/// power-efficient route to the gateway"). "Down" nodes are never baked into the graph itself -- callers pass
/// an <c>excluded</c> set per call, because which nodes are down changes live while the topology does not.
/// </summary>
public sealed class Graph
{
    public readonly record struct Edge(string Neighbor, double Weight);

    private readonly Dictionary<string, List<Edge>> _adjacency = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<string> Nodes => _adjacency.Keys;

    public void AddNode(string id)
    {
        if (!_adjacency.ContainsKey(id))
            _adjacency[id] = new List<Edge>();
    }

    /// <summary>Adds an undirected edge, registering both directions in the adjacency list.</summary>
    public void AddEdge(string a, string b, double weight)
    {
        AddNode(a);
        AddNode(b);
        _adjacency[a].Add(new Edge(b, weight));
        _adjacency[b].Add(new Edge(a, weight));
    }

    public IReadOnlyList<Edge> Neighbors(string id) =>
        _adjacency.TryGetValue(id, out var edges) ? edges : Array.Empty<Edge>();

    /// <summary>
    /// Breadth-first search from <paramref name="start"/>, never stepping onto a node in
    /// <paramref name="excluded"/> (the "down" nodes). Returns every node reachable this way, start included,
    /// and the BFS parent pointers needed to reconstruct a hop-by-hop path to any of them.
    /// </summary>
    public (HashSet<string> Reachable, Dictionary<string, string> Parent) BreadthFirstSearch(string start, ISet<string>? excluded = null)
    {
        excluded ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parent = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!_adjacency.ContainsKey(start) || excluded.Contains(start))
            return (reachable, parent);

        var queue = new Queue<string>();
        reachable.Add(start);
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var edge in Neighbors(current))
            {
                if (excluded.Contains(edge.Neighbor) || reachable.Contains(edge.Neighbor))
                    continue;

                reachable.Add(edge.Neighbor);
                parent[edge.Neighbor] = current;
                queue.Enqueue(edge.Neighbor);
            }
        }

        return (reachable, parent);
    }

    /// <summary>
    /// Depth-first search from <paramref name="start"/> (iterative, with an explicit stack), skipping
    /// <paramref name="excluded"/> nodes. Returns the nodes in visit order. Implemented alongside BFS as the
    /// brief's bonus ("implementing both is a bonus").
    /// </summary>
    public List<string> DepthFirstSearch(string start, ISet<string>? excluded = null)
    {
        excluded ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();

        if (!_adjacency.ContainsKey(start) || excluded.Contains(start))
            return order;

        var stack = new Stack<string>();
        stack.Push(start);

        while (stack.Count > 0)
        {
            var current = stack.Pop();
            if (!visited.Add(current))
                continue;

            order.Add(current);

            foreach (var edge in Neighbors(current))
            {
                if (!excluded.Contains(edge.Neighbor) && !visited.Contains(edge.Neighbor))
                    stack.Push(edge.Neighbor);
            }
        }

        return order;
    }

    /// <summary>
    /// Hop-by-hop path from <paramref name="start"/> to <paramref name="target"/> that never crosses an
    /// <paramref name="excluded"/> node, found with BFS (so it is the fewest-hops route, not necessarily the
    /// cheapest -- that is what the MST is for). Returns null if no such path exists.
    /// </summary>
    public (List<string> Path, double Cost)? FindPath(string start, string target, ISet<string>? excluded = null)
    {
        excluded ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!_adjacency.ContainsKey(start) || !_adjacency.ContainsKey(target) ||
            excluded.Contains(start) || excluded.Contains(target))
            return null;

        if (string.Equals(start, target, StringComparison.OrdinalIgnoreCase))
            return (new List<string> { start }, 0);

        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { start };
        var parent = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var costToParent = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var queue = new Queue<string>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (string.Equals(current, target, StringComparison.OrdinalIgnoreCase))
                break;

            foreach (var edge in Neighbors(current))
            {
                if (excluded.Contains(edge.Neighbor) || visited.Contains(edge.Neighbor))
                    continue;

                visited.Add(edge.Neighbor);
                parent[edge.Neighbor] = current;
                costToParent[edge.Neighbor] = edge.Weight;
                queue.Enqueue(edge.Neighbor);
            }
        }

        if (!visited.Contains(target))
            return null;

        var path = new List<string>();
        var totalCost = 0.0;
        var node = target;
        while (!string.Equals(node, start, StringComparison.OrdinalIgnoreCase))
        {
            path.Add(node);
            totalCost += costToParent[node];
            node = parent[node];
        }
        path.Add(start);
        path.Reverse();

        return (path, totalCost);
    }

    public readonly record struct MstEdge(string From, string To, double Weight);

    /// <summary>
    /// Prim's algorithm, grown from <paramref name="root"/> using a <see cref="PriorityQueue{TElement,TPriority}"/>
    /// keyed by edge weight (lower = served first). Chosen over Kruskal's because the mesh is naturally explored
    /// outward from the gateway, so growing one tree from that root needs no separate union-find structure.
    /// Only nodes outside <paramref name="excluded"/> are considered, so the MST is always "online nodes only".
    /// A disconnected graph never throws: any online node Prim's cannot reach comes back in
    /// <c>UnreachableNodes</c> instead, as a (single-component) spanning forest root would require.
    /// </summary>
    public (List<MstEdge> Edges, double TotalWeight, HashSet<string> Reached, List<string> UnreachableNodes)
        ComputeMinimumSpanningTree(string root, ISet<string>? excluded = null)
    {
        excluded ??= new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var edges = new List<MstEdge>();
        var reached = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var unreachable = new List<string>();

        var candidateNodes = _adjacency.Keys.Where(n => !excluded.Contains(n)).ToList();

        if (!candidateNodes.Contains(root, StringComparer.OrdinalIgnoreCase))
            return (edges, 0, reached, candidateNodes); // the root itself is down/missing: nothing is reachable

        var bestCost = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
        var bestParent = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pq = new PriorityQueue<string, double>();

        foreach (var node in candidateNodes)
            bestCost[node] = double.PositiveInfinity;

        bestCost[root] = 0;
        pq.Enqueue(root, 0);

        while (pq.Count > 0)
        {
            var current = pq.Dequeue();
            if (reached.Contains(current))
                continue;

            reached.Add(current);
            if (bestParent.TryGetValue(current, out var parent))
            {
                edges.Add(new MstEdge(parent, current, bestCost[current]));
            }

            foreach (var edge in Neighbors(current))
            {
                if (excluded.Contains(edge.Neighbor) || reached.Contains(edge.Neighbor))
                    continue;

                if (edge.Weight < bestCost.GetValueOrDefault(edge.Neighbor, double.PositiveInfinity))
                {
                    bestCost[edge.Neighbor] = edge.Weight;
                    bestParent[edge.Neighbor] = current;
                    pq.Enqueue(edge.Neighbor, edge.Weight);
                }
            }
        }

        unreachable = candidateNodes.Where(n => !reached.Contains(n)).ToList();
        var totalWeight = edges.Sum(e => e.Weight);
        return (edges, totalWeight, reached, unreachable);
    }

    /// <summary>Builds a new, smaller <see cref="Graph"/> containing only the given MST edges, used to walk "path to the gateway along the MST" (the MST is itself a tree, so there is exactly one path between any two of its nodes).</summary>
    public static Graph FromEdges(IEnumerable<MstEdge> edges)
    {
        var graph = new Graph();
        foreach (var edge in edges)
            graph.AddEdge(edge.From, edge.To, edge.Weight);
        return graph;
    }
}
