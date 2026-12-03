namespace SmartX.Api.Services;

/// <summary>
/// A generic, self-balancing AVL tree, written from scratch (no <see cref="SortedDictionary{TKey,TValue}"/> or
/// <see cref="SortedSet{T}"/> underneath). Part 3's telemetry history is keyed by timestamp and stored here so a
/// range query only walks the subtrees that can contain a match, instead of scanning every reading.
///
/// Complexity: Insert is O(log n) (height-balanced by rotations after every insert). Find is O(log n).
/// RangeQuery is O(log n + k), where k is the number of matching entries: the tree is pruned at every node whose
/// whole subtree falls outside [from, to], and only the overlapping branches are descended into.
/// </summary>
/// <typeparam name="TKey">Must be totally ordered; equal timestamps are handled by the caller composing a
/// composite key (see <c>TimelineKey</c> in <see cref="TelemetryTreeStore"/>), not by this class.</typeparam>
/// <typeparam name="TValue">The payload stored against each key.</typeparam>
public sealed class AvlTree<TKey, TValue> where TKey : IComparable<TKey>
{
    private sealed class Node
    {
        public TKey Key = default!;
        public TValue Value = default!;
        public Node? Left;
        public Node? Right;
        public int Height = 1;
    }

    private Node? _root;

    /// <summary>Number of entries currently stored. Tracked on every insert so it is O(1) to read.</summary>
    public int Count { get; private set; }

    /// <summary>Height of the tree (0 for an empty tree). An AVL tree keeps this at O(log n).</summary>
    public int Height => HeightOf(_root);

    private static int HeightOf(Node? node) => node?.Height ?? 0;

    private static int BalanceFactor(Node node) => HeightOf(node.Left) - HeightOf(node.Right);

    private static void Recalculate(Node node) => node.Height = 1 + Math.Max(HeightOf(node.Left), HeightOf(node.Right));

    /// <summary>Inserts a new key/value pair. Throws if the key is already present (callers should use a composite key for duplicates, e.g. timestamp + sequence number).</summary>
    public void Insert(TKey key, TValue value)
    {
        _root = InsertNode(_root, key, value);
    }

    private Node InsertNode(Node? node, TKey key, TValue value)
    {
        if (node == null)
        {
            Count++;
            return new Node { Key = key, Value = value };
        }

        var cmp = key.CompareTo(node.Key);
        if (cmp < 0)
            node.Left = InsertNode(node.Left, key, value);
        else if (cmp > 0)
            node.Right = InsertNode(node.Right, key, value);
        else
            throw new ArgumentException($"Key '{key}' already exists in the tree.", nameof(key));

        return Rebalance(node);
    }

    /// <summary>Exact-key lookup. O(log n).</summary>
    public bool Find(TKey key, out TValue value)
    {
        var node = _root;
        while (node != null)
        {
            var cmp = key.CompareTo(node.Key);
            if (cmp == 0)
            {
                value = node.Value;
                return true;
            }

            node = cmp < 0 ? node.Left : node.Right;
        }

        value = default!;
        return false;
    }

    /// <summary>Smallest key's value, or false if the tree is empty.</summary>
    public bool Min(out TValue value)
    {
        var node = _root;
        if (node == null) { value = default!; return false; }
        while (node.Left != null) node = node.Left;
        value = node.Value;
        return true;
    }

    /// <summary>Largest key's value, or false if the tree is empty.</summary>
    public bool Max(out TValue value)
    {
        var node = _root;
        if (node == null) { value = default!; return false; }
        while (node.Right != null) node = node.Right;
        value = node.Value;
        return true;
    }

    /// <summary>Ascending in-order traversal of every value in the tree.</summary>
    public IEnumerable<TValue> InOrder()
    {
        foreach (var value in InOrderNode(_root))
            yield return value;
    }

    private static IEnumerable<TValue> InOrderNode(Node? node)
    {
        if (node == null) yield break;
        foreach (var v in InOrderNode(node.Left)) yield return v;
        yield return node.Value;
        foreach (var v in InOrderNode(node.Right)) yield return v;
    }

    /// <summary>
    /// All values whose key lies in [from, to] inclusive, in ascending key order. Visits only the subtrees that
    /// can contain a match: a left subtree is skipped once the current key is already below <paramref name="from"/>,
    /// and a right subtree is skipped once the current key is already above <paramref name="to"/>.
    /// </summary>
    public List<TValue> RangeQuery(TKey from, TKey to)
    {
        var result = new List<TValue>();
        RangeQueryNode(_root, from, to, result);
        return result;
    }

    private static void RangeQueryNode(Node? node, TKey from, TKey to, List<TValue> result)
    {
        if (node == null) return;

        // Only descend left if something in that subtree could be >= from.
        if (node.Key.CompareTo(from) > 0)
            RangeQueryNode(node.Left, from, to, result);

        if (node.Key.CompareTo(from) >= 0 && node.Key.CompareTo(to) <= 0)
            result.Add(node.Value);

        // Only descend right if something in that subtree could be <= to.
        if (node.Key.CompareTo(to) < 0)
            RangeQueryNode(node.Right, from, to, result);
    }

    private static Node Rebalance(Node node)
    {
        Recalculate(node);
        var balance = BalanceFactor(node);

        // Left-heavy
        if (balance > 1)
        {
            if (BalanceFactor(node.Left!) < 0)
                node.Left = RotateLeft(node.Left!); // left-right case
            return RotateRight(node);
        }

        // Right-heavy
        if (balance < -1)
        {
            if (BalanceFactor(node.Right!) > 0)
                node.Right = RotateRight(node.Right!); // right-left case
            return RotateLeft(node);
        }

        return node;
    }

    private static Node RotateRight(Node y)
    {
        var x = y.Left!;
        var t2 = x.Right;

        x.Right = y;
        y.Left = t2;

        Recalculate(y);
        Recalculate(x);
        return x;
    }

    private static Node RotateLeft(Node x)
    {
        var y = x.Right!;
        var t2 = y.Left;

        y.Left = x;
        x.Right = t2;

        Recalculate(x);
        Recalculate(y);
        return y;
    }
}
