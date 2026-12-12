namespace VisionCortex;

/// <summary>Union-find forest with path compression and union by rank.</summary>
public sealed class Forests<T> where T : notnull
{
    private readonly List<int> _parents = [];
    private readonly List<ushort> _ranks = [];
    private readonly Dictionary<T, int> _labels = [];
    public int CountSets()
    {
        var roots = new HashSet<int>();
        for (var i = 0; i < _parents.Count; i++) roots.Add(FindRoot(i));
        return roots.Count;
    }
    public void MakeSet(T item)
    {
        if (_labels.ContainsKey(item)) return;
        var id = _parents.Count; _labels.Add(item, id); _parents.Add(id); _ranks.Add(0);
    }
    public int? FindSet(T item) => _labels.TryGetValue(item, out var label) ? FindRoot(label) : null;
    public void Union(T item1, T item2)
    {
        var x = FindSet(item1); var y = FindSet(item2);
        if (x is null || y is null) return;
        if (_ranks[x.Value] > _ranks[y.Value]) _parents[y.Value] = x.Value;
        else if (_ranks[x.Value] < _ranks[y.Value]) _parents[x.Value] = y.Value;
        else { _parents[x.Value] = y.Value; _ranks[y.Value] = checked((ushort)(_ranks[y.Value] + 1)); }
    }
    public List<List<int>> GroupItems(IReadOnlyList<T> items)
    {
        var groups = new Dictionary<int, List<int>>(); var missing = new List<int>();
        for (var i = 0; i < items.Count; i++)
        {
            var root = FindSet(items[i]);
            if (root is null) missing.Add(i);
            else { if (!groups.TryGetValue(root.Value, out var group)) groups[root.Value] = group = []; group.Add(i); }
        }
        var result = groups.Values.ToList();
        if (missing.Count > 0) result.Add(missing);
        return result;
    }
    private int FindRoot(int label)
    {
        var root = label;
        while (_parents[root] != root) root = _parents[root];
        while (_parents[label] != label) { var next = _parents[label]; _parents[label] = root; label = next; }
        return root;
    }
}

public static class DisjointSetGrouping
{
    public static List<List<T>> GroupBy<T>(IReadOnlyList<T> items, Func<T, T, bool> shouldGroup)
    {
        ArgumentNullException.ThrowIfNull(items); ArgumentNullException.ThrowIfNull(shouldGroup);
        var sets = new Forests<int>();
        for (var i = 0; i < items.Count; i++) sets.MakeSet(i);
        for (var i = 0; i < items.Count; i++)
        for (var j = i + 1; j < items.Count; j++)
            if (shouldGroup(items[i], items[j])) sets.Union(i, j);
        var indexToRoot = Enumerable.Range(0, items.Count).ToDictionary(i => i, i => sets.FindSet(i)!.Value);
        var rootToGroup = new Dictionary<int, int>(); var result = new List<List<T>>();
        for (var i = items.Count - 1; i >= 0; i--)
        {
            var root = indexToRoot[i];
            if (!rootToGroup.TryGetValue(root, out var groupIndex)) { groupIndex = result.Count; rootToGroup.Add(root, groupIndex); result.Add([]); }
            result[groupIndex].Add(items[i]);
        }
        return result;
    }

    public static List<List<T>> GroupByCachedKey<T, TKey>(IReadOnlyList<T> items, Func<T, TKey> extractKey, Func<TKey, TKey, bool> shouldGroup) where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(extractKey);
        var keys = items.Select(extractKey).ToArray();
        return GroupBy(Enumerable.Range(0, items.Count).ToArray(), (a,b) => shouldGroup(keys[a], keys[b]))
            .Select(group => group.Select(i => items[i]).ToList()).ToList();
    }
}
