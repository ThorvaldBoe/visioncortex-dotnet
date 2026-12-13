namespace VisionCortex.ColorClusters;

public enum KeyingAction { Keep, Discard }

public sealed record RunnerConfig
{
    public bool Diagonal { get; init; }
    public uint Hierarchical { get; init; } = ColorClusterConstants.HierarchicalMax;
    public int BatchSize { get; init; } = 25600;
    public int GoodMinArea { get; init; } = 16;
    public int GoodMaxArea { get; init; } = 256 * 256;
    public int IsSameColorA { get; init; } = 4;
    public int IsSameColorB { get; init; } = 1;
    public int DeepenDiff { get; init; } = 64;
    public int HollowNeighbours { get; init; } = 1;
    public Color KeyColor { get; init; }
    public KeyingAction KeyingAction { get; init; }
}

public sealed class NeighbourInfo(ClusterIndex index, int diff)
{
    public ClusterIndex Index { get; } = index;
    public int Diff { get; } = diff;
}

public sealed class Runner(RunnerConfig config, ColorImage image)
{
    public RunnerConfig Config { get; private set; } = config;
    private ColorImage _image = image;

    public Runner() : this(new RunnerConfig(), new ColorImage(0, 0)) { }
    public void Init(ColorImage image) => _image = image;
    public Builder Builder()
    {
        if (Config.IsSameColorA >= 8)
            throw new InvalidOperationException("is_same_color_a must be less than 8.");
        return new Builder()
            .From(_image)
            .Diagonal(Config.Diagonal)
            .Hierarchical(Config.Hierarchical)
            .BatchSize(unchecked((uint)Config.BatchSize))
            .Key(Config.KeyColor)
            .KeyingAction(Config.KeyingAction)
            .Same((a, b) => ColorSame(a, b, Config.IsSameColorA, Config.IsSameColorB))
            .Diff(ColorDiff)
            .Deepen((view, patch, neighbors) => PatchGood(view, patch, Config.GoodMinArea, Config.GoodMaxArea)
                && neighbors[0].Diff > Config.DeepenDiff)
            .Hollow((_, _, neighbors) => neighbors.Count <= Config.HollowNeighbours);
    }
    public IncrementalBuilder Start() => Builder().Start();
    public Clusters Run() => Builder().Run();

    public static int ColorDiff(Color a, Color b)
    {
        var dr = Math.Abs((int)a.R - b.R); var dg = Math.Abs((int)a.G - b.G); var db = Math.Abs((int)a.B - b.B);
        return checked(dr + dg + db);
    }

    public static bool ColorSame(Color a, Color b, int shift, int threshold)
    {
#if DEBUG
        if ((uint)shift >= 8) throw new ArgumentOutOfRangeException(nameof(shift));
#else
        shift &= 7;
#endif
        var dr = ((int)(a.R >> shift)) - (b.R >> shift);
        var dg = ((int)(a.G >> shift)) - (b.G >> shift);
        var db = ((int)(a.B >> shift)) - (b.B >> shift);
        return Math.Abs(dr) <= threshold && Math.Abs(dg) <= threshold && Math.Abs(db) <= threshold;
    }

    private static bool PatchGood(ClustersView view, ColorCluster patch, int min, int max)
    {
        if (min < patch.Area && patch.Area < max
            && (min == 0 || patch.Perimeter(view) < patch.Area)) return true;
        return false;
    }
}

public sealed class Builder
{
    private ColorImage? _image;
    private bool _diagonal = true;
    private uint _hierarchical = ColorClusterConstants.HierarchicalMax;
    private uint _batchSize = 10000;
    private Color _key;
    private KeyingAction _keyingAction;
    private Func<Color, Color, bool>? _same;
    private Func<Color, Color, int>? _diff;
    private Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool>? _deepen;
    private Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool>? _hollow;

    public Builder From(ColorImage image) { _image = image; return this; }
    public Builder Diagonal(bool value) { _diagonal = value; return this; }
    public Builder Hierarchical(uint value) { _hierarchical = value; return this; }
    public Builder BatchSize(uint value) { _batchSize = value; return this; }
    public Builder Key(Color value) { _key = value; return this; }
    public Builder KeyingAction(KeyingAction value) { _keyingAction = value; return this; }
    public Builder Same(Func<Color, Color, bool> value) { _same = value; return this; }
    public Builder Diff(Func<Color, Color, int> value) { _diff = value; return this; }
    public Builder Deepen(Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> value) { _deepen = value; return this; }
    public Builder Hollow(Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> value) { _hollow = value; return this; }

    public Clusters Run()
    {
        var implementation = IntoImplementation();
        while (!implementation.Tick()) { }
        return implementation.Result();
    }
    public IncrementalBuilder Start() => new(IntoImplementation());

    private BuilderImplementation IntoImplementation()
    {
        if (_image is null) throw new InvalidOperationException("Builder.From(image) must be called before Run/Start.");
        if (_same is null || _diff is null || _deepen is null || _hollow is null)
            throw new InvalidOperationException("All color clustering callbacks must be provided before Run/Start.");
        return new(_diagonal, _hierarchical, _batchSize, _key, _keyingAction, _same, _diff, _deepen, _hollow, _image);
    }
}

public sealed class IncrementalBuilder
{
    private BuilderImplementation? _implementation;
    internal IncrementalBuilder(BuilderImplementation implementation) => _implementation = implementation;
    public bool Tick() => Current.Tick();
    public ClustersView View() => Current.View();
    public uint Progress => Current.Progress;
    public Clusters Result()
    {
        var implementation = Current;
        _implementation = null;
        return implementation.Result();
    }
    private BuilderImplementation Current => _implementation ?? throw new InvalidOperationException("The result has already been taken.");
}

internal sealed class BuilderImplementation
{
    private sealed class AreaBucket(uint area)
    {
        public uint Area { get; } = area;
        public uint Count { get; set; }
        public List<uint> ClusterIndices { get; } = [];
        public bool IndicesAreSorted { get; set; } = true;
    }

    private readonly bool _diagonal;
    private readonly uint _hierarchical;
    private readonly uint _batchSize;
    private readonly Color _key;
    private readonly KeyingAction _keyingAction;
    private readonly Func<Color, Color, bool> _same;
    private readonly Func<Color, Color, int> _diff;
    private readonly Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> _deepen;
    private readonly Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> _hollow;
    private readonly byte[] _pixels;
    private readonly uint _width;
    private readonly uint _height;
    private readonly ClusterIndex[] _clusterIndices;
    private ColorCluster[]? _clusterViewData;
    private readonly List<ColorCluster> _clusters = [new ColorCluster()];
    private readonly List<AreaBucket> _clusterAreas = [];
    private readonly List<ClusterIndex> _clustersOutput = [];
    private uint _stage = 1;
    private uint _iteration;
    private uint _nextIndex = 1;

    internal BuilderImplementation(bool diagonal, uint hierarchical, uint batchSize, Color key, KeyingAction keyingAction,
        Func<Color, Color, bool> same, Func<Color, Color, int> diff,
        Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> deepen,
        Func<ClustersView, ColorCluster, IReadOnlyList<NeighbourInfo>, bool> hollow, ColorImage image)
    {
        _diagonal = diagonal; _hierarchical = hierarchical; _batchSize = batchSize; _key = key; _keyingAction = keyingAction;
        _same = same; _diff = diff; _deepen = deepen; _hollow = hollow;
        _width = checked((uint)image.Width); _height = checked((uint)image.Height);
        _pixels = image.CopyPixels();
        _clusterIndices = new ClusterIndex[_pixels.Length / 4];
    }

    public bool Tick()
    {
        if (_stage == 1)
        {
            if (Stage1())
            {
                if (_hierarchical != 0) { _stage++; _iteration = 0; }
                else { Stage1Output(); _stage += 2; }
            }
            return false;
        }
        if (_stage == 2)
        {
            var runs = Math.Max(1u, _iteration / 16);
            for (var i = 0u; i < runs; i++)
            {
                if (Stage2()) { _stage++; _iteration = 0; break; }
            }
            return false;
        }
        return true;
    }

    public uint Progress => _stage switch
    {
        1 => _clusterIndices.Length == 0 ? 0 : 50u * _iteration / (uint)_clusterIndices.Length,
        2 => _clusterAreas.Count == 0 ? 50 : 50u + 50u * _iteration / (uint)_clusterAreas.Count,
        _ => 100,
    };

    public ClustersView View() => new(_width, _height, _pixels, _clusters.ToArray(), _clusterIndices, _clustersOutput.ToArray());

    private ClustersView ProcessingView() => new(_width, _height, _pixels, _clusterViewData ??= _clusters.ToArray(), _clusterIndices, new OutputSnapshot(_clustersOutput));

    private sealed class OutputSnapshot(List<ClusterIndex> source) : IReadOnlyList<ClusterIndex>
    {
        private readonly int _count = source.Count;
        public int Count => _count;
        public ClusterIndex this[int index] => (uint)index < (uint)_count ? source[index] : throw new ArgumentOutOfRangeException(nameof(index));
        public IEnumerator<ClusterIndex> GetEnumerator()
        {
            for (var index = 0; index < _count; index++) yield return source[index];
        }
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public Clusters Result()
    {
        var output = _clustersOutput.Where(index => _clusters[(int)index.Value].Sum.Counter > 0).ToArray();
        return new(_width, _height, _pixels, _clusters.ToArray(), _clusterIndices, output);
    }

    private bool Stage1()
    {
        var length = _clusterIndices.Length;
        var end = Math.Min((ulong)_iteration + _batchSize, uint.MaxValue);
        for (var i = (ulong)_iteration; i < end && i < (ulong)length; i++)
        {
            var ii = (uint)i;
            var x = (int)(ii % _width); var y = (int)(ii / _width);
            var color = PixelAt(x, y); var up = PixelAt(x, y - 1); var left = PixelAt(x - 1, y); var upLeft = PixelAt(x - 1, y - 1);
            var clusterUp = y > 0 ? _clusterIndices[(int)(_width * (uint)(y - 1) + (uint)x)] : default;
            var clusterLeft = x > 0 ? _clusterIndices[(int)(_width * (uint)y + (uint)(x - 1))] : default;
            var clusterUpLeft = x > 0 && y > 0 ? _clusterIndices[(int)(_width * (uint)(y - 1) + (uint)(x - 1))] : default;

            if (clusterLeft != clusterUp && IsSame(left, up)
                && (_diagonal || IsSame(color, left) && IsSame(color, up)))
            {
                if (GetCluster(clusterLeft).Area <= GetCluster(clusterUp).Area)
                {
                    CombineClusters(clusterLeft, clusterUp);
                    if (clusterLeft.Value == _nextIndex - 1 && _nextIndex == _clusters.Count) _nextIndex--;
                    clusterLeft = clusterUp;
                }
                else { CombineClusters(clusterUp, clusterLeft); clusterUp = clusterLeft; }
            }

            var c = color!.Value;
            if (_key != default && c == _key)
            {
                if (_keyingAction == KeyingAction.Keep) GetCluster(default).Add(ii, c, x, y);
            }
            else if (IsSame(color, up) && IsSame(color, upLeft))
            {
                _clusterIndices[(int)ii] = clusterUp; GetCluster(clusterUp).Add(ii, c, x, y);
            }
            else if (IsSame(color, left) && IsSame(color, upLeft))
            {
                _clusterIndices[(int)ii] = clusterLeft; GetCluster(clusterLeft).Add(ii, c, x, y);
            }
            else if (_diagonal && IsSame(color, upLeft))
            {
                _clusterIndices[(int)ii] = clusterUpLeft; GetCluster(clusterUpLeft).Add(ii, c, x, y);
            }
            else
            {
                var cluster = new ColorCluster(); cluster.Add(ii, c, x, y);
                if (_nextIndex < _clusters.Count) _clusters[(int)_nextIndex] = cluster; else _clusters.Add(cluster);
                _clusterIndices[(int)ii] = new(_nextIndex++);
            }
        }

        _iteration = checked(_iteration + _batchSize);
        if (_iteration >= length) { PrepareStage2(); return true; }
        return false;
    }

    private void Stage1Output()
    {
        var output = _clusters.Select((cluster, index) => (Index: (uint)index, Area: cluster.Area))
            .Where(static item => item.Area > 0)
            .OrderBy(static item => (ulong)item.Area * 65535 + item.Index);
        _clustersOutput.AddRange(output.Select(static item => new ClusterIndex(item.Index)));
    }

    private void PrepareStage2()
    {
        foreach (var cluster in _clusters) cluster.ResidueSum = cluster.Sum;
        _clusterAreas.Clear();
        var buckets = new SortedDictionary<uint, AreaBucket>();
        for (var index = 0; index < _clusters.Count; index++)
        {
            var area = (uint)_clusters[index].Area;
            if (area == 0) continue;
            if (!buckets.TryGetValue(area, out var bucket))
            {
                bucket = new(area);
                buckets.Add(area, bucket);
            }
            bucket.ClusterIndices.Add((uint)index);
            bucket.Count++;
        }
        _clusterAreas.AddRange(buckets.Values);
    }

    private bool Stage2()
    {
        if (_clusterAreas.Count == 0) return true;
        var bucket = _clusterAreas[(int)_iteration];
        if (bucket.Count == 0)
        {
            _iteration++;
            return _iteration == _clusterAreas.Count;
        }

        var currentArea = bucket.Area;
        var canDiscardPixels = _keyingAction == KeyingAction.Discard && _key != default;
        if (!bucket.IndicesAreSorted)
        {
            bucket.ClusterIndices.Sort();
            bucket.IndicesAreSorted = true;
        }
        foreach (var clusterIndex in bucket.ClusterIndices)
        {
            var index = new ClusterIndex(clusterIndex);
            var cluster = GetCluster(index);
            if ((uint)cluster.Area != currentArea) continue;
            if (currentArea > _hierarchical) { _clustersOutput.Add(index); continue; }

            var ownColor = cluster.Color;
            var view = ProcessingView();
            var infos = cluster.Neighbours(view)
                .Where(other => GetCluster(other).Sum.Counter > 0)
                .Select(other => new NeighbourInfo(other, _diff(ownColor, GetCluster(other).Color)))
                .OrderBy(info => (long)info.Diff * 65535 + info.Index.Value)
                .ToList();

            if (infos.Count == 0)
            {
                if (_iteration == _clusterAreas.Count - 1 || canDiscardPixels) _clustersOutput.Add(index);
                continue;
            }

            var target = infos[0].Index;
            var deepen = _hierarchical == ColorClusterConstants.HierarchicalMax && _deepen(view, GetCluster(index), infos);
            var hollow = _hollow(view, GetCluster(index), infos);
            if (deepen) _clustersOutput.Add(index);

            var targetArea = (uint)GetCluster(target).Area;
            var targetBucket = _clusterAreas.BinarySearchBy(targetArea, static area => area.Area);
            if (targetBucket < 0) throw new InvalidOperationException("Target cluster area is absent from the hierarchy.");
            _clusterAreas[targetBucket].Count--;
            MergeClusterInto(index, target, deepen, hollow);
            var updatedArea = (uint)GetCluster(target).Area;
            var updatedBucket = _clusterAreas.BinarySearchBy(updatedArea, static area => area.Area);
            if (updatedBucket >= 0)
            {
                var updatedAreaBucket = _clusterAreas[updatedBucket];
                updatedAreaBucket.Count++;
                updatedAreaBucket.ClusterIndices.Add(target.Value);
                updatedAreaBucket.IndicesAreSorted = false;
            }
            else
            {
                var updatedAreaBucket = new AreaBucket(updatedArea) { Count = 1, IndicesAreSorted = false };
                updatedAreaBucket.ClusterIndices.Add(target.Value);
                _clusterAreas.Insert(~updatedBucket, updatedAreaBucket);
            }
        }

        _iteration++;
        return _iteration == _clusterAreas.Count;
    }

    private void MergeClusterInto(ClusterIndex from, ClusterIndex to, bool deepen, bool hollow)
    {
        if (!deepen)
        {
            var residue = GetCluster(from).ResidueSum;
            var target = GetCluster(to); var residueSum = target.ResidueSum; residueSum.Merge(residue); target.ResidueSum = residueSum;
            CombineClusters(from, to);
        }
        else
        {
            CombineClustersClone(from, to);
            if (hollow)
            {
                GetCluster(to).Holes.AddRange(GetCluster(from).Indices);
                GetCluster(to).NumHoles++;
            }
            GetCluster(from).MergedInto = to;
            GetCluster(to).Depth++;
        }
    }

    private void CombineClustersClone(ClusterIndex from, ClusterIndex to)
    {
        var source = GetCluster(from);
        var sum = source.Sum; var rect = source.Rect; var indices = source.Indices.ToArray();
        CombineClusters(from, to);
        source.Sum = sum; source.Rect = rect; source.Indices.Clear(); source.Indices.AddRange(indices);
    }

    private void CombineClusters(ClusterIndex from, ClusterIndex to)
    {
        var source = GetCluster(from); var target = GetCluster(to);
        foreach (var index in source.Indices) _clusterIndices[(int)index] = to;
        target.Indices.AddRange(source.Indices);
        var sum = target.Sum; sum.Merge(source.Sum); target.Sum = sum;
        var rect = target.Rect; rect.Merge(source.Rect); target.Rect = rect;
        var cleared = source.Sum; cleared.Clear(); source.Sum = cleared; source.Rect = default; source.Indices.Clear();
    }

    private ColorCluster GetCluster(ClusterIndex index) => _clusters[(int)index.Value];
    private bool IsSame(Color? left, Color? right) => left is { } l && right is { } r && _same(l, r);
    private Color? PixelAt(int x, int y)
    {
        if (x < 0 || y < 0) return null;
        var index = (ulong)(uint)y * _width + (uint)x;
        if (index * 4 + 3 >= (ulong)_pixels.Length) return null;
        var offset = (int)(index * 4);
        return new(_pixels[offset], _pixels[offset + 1], _pixels[offset + 2], _pixels[offset + 3]);
    }
}

internal static class SortedListExtensions
{
    internal static int BinarySearchBy<T>(this IReadOnlyList<T> list, uint key, Func<T, uint> selector)
    {
        var lo = 0; var hi = list.Count - 1;
        while (lo <= hi)
        {
            var mid = lo + ((hi - lo) >> 1);
            var comparison = selector(list[mid]).CompareTo(key);
            if (comparison == 0) return mid;
            if (comparison < 0) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }
}

