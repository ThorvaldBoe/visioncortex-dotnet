namespace VisionCortex;

/// <summary>Opaque 32-bit representative label used by a disjoint-set forest.</summary>
public readonly record struct Label : IComparable<Label>
{
    private readonly uint _value;
    internal int Index => checked((int)_value);
    private Label(uint value) => _value = value;
    public static Label From(nuint value) => new(unchecked((uint)value));
    public int CompareTo(Label other) => _value.CompareTo(other._value);
    public override string ToString() => $"Label({_value})";
}

/// <summary>Union-find forest with path compression and union by rank.</summary>
public sealed class Forests<T> where T : notnull
{
    private readonly List<Label> _parents = [];
    private readonly List<ushort> _ranks = [];
    private readonly Dictionary<T, Label> _labels = [];
    public nuint CountSets()
    {
        var roots = new HashSet<Label>();
        for (var i = 0; i < _parents.Count; i++) roots.Add(FindRoot(_parents[i]));
        return (nuint)roots.Count;
    }
    public void MakeSet(T item)
    {
        if (_labels.ContainsKey(item)) return;
        var label = Label.From((nuint)_parents.Count); _labels.Add(item, label); _parents.Add(label); _ranks.Add(0);
    }
    public Label? FindSet(T item) => _labels.TryGetValue(item, out var label) ? FindRoot(label) : null;
    public void Union(T item1, T item2)
    {
        var x = FindSet(item1); var y = FindSet(item2);
        if (x is null || y is null) return;
        if (_ranks[x.Value.Index] > _ranks[y.Value.Index]) _parents[y.Value.Index] = x.Value;
        else if (_ranks[x.Value.Index] < _ranks[y.Value.Index]) _parents[x.Value.Index] = y.Value;
        else { _parents[x.Value.Index] = y.Value; _ranks[y.Value.Index] = checked((ushort)(_ranks[y.Value.Index] + 1)); }
    }
    public List<List<nuint>> GroupItems(IReadOnlyList<T> items)
    {
        var groups = new Dictionary<Label, List<nuint>>(); var missing = new List<nuint>();
        for (var i = 0; i < items.Count; i++)
        {
            var root = FindSet(items[i]);
            if (root is null) missing.Add((nuint)i);
            else { if (!groups.TryGetValue(root.Value, out var group)) groups[root.Value] = group = []; group.Add((nuint)i); }
        }
        var result = groups.Values.ToList();
        if (missing.Count > 0) result.Add(missing);
        return result;
    }
    private Label FindRoot(Label label)
    {
        var root = label;
        while (_parents[root.Index] != root) root = _parents[root.Index];
        while (_parents[label.Index] != label) { var next = _parents[label.Index]; _parents[label.Index] = root; label = next; }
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
        var rootToGroup = new Dictionary<Label, int>(); var result = new List<List<T>>();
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
