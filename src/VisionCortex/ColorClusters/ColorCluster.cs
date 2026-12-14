namespace VisionCortex.ColorClusters;

/// <summary>Public constants exported by VisionCortex's color-clustering module.</summary>
public static class ColorClusterConstants
{
    public const uint HierarchicalMax = uint.MaxValue;
    public static ClusterIndex Zero => default;
}

public readonly record struct ClusterIndex(uint Value) : IComparable<ClusterIndex>
{
    public int CompareTo(ClusterIndex other) => Value.CompareTo(other.Value);
    public static implicit operator uint(ClusterIndex index) => index.Value;
    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class ColorCluster
{
    public List<uint> Indices { get; } = [];
    public List<uint> Holes { get; } = [];
    public uint NumHoles { get; internal set; }
    public uint Depth { get; internal set; }
    public ColorSum Sum { get; internal set; }
    public ColorSum ResidueSum { get; internal set; }
    public BoundingRect Rect { get; internal set; }
    public ClusterIndex MergedInto { get; internal set; }

    public nuint Area => (nuint)Indices.Count;
    public IEnumerable<uint> Iterate() => Indices;
    public Color Color => Sum.Average();
    public Color ResidueColor => ResidueSum.Average();

    public void Add(uint index, Color color, int x, int y)
    {
        Indices.Add(index);
        var sum = Sum;
        sum.Add(color);
        Sum = sum;
        var rect = Rect;
        rect.AddXY(x, y);
        Rect = rect;
    }

    public BinaryImage ToImage(ClustersView parent) => ToImageWithHole(parent.Width, true);

    public BinaryImage ToImageWithHole(uint parentWidth, bool hole)
    {
        var image = new BinaryImage(Rect.Width, Rect.Height);
        foreach (var index in Indices)
        {
            var x = checked((int)(index % parentWidth) - Rect.Left);
            var y = checked((int)(index / parentWidth) - Rect.Top);
            image.SetPixel(x, y, true);
        }
        if (hole)
            foreach (var index in Holes)
            {
                var x = checked((int)(index % parentWidth) - Rect.Left);
                var y = checked((int)(index / parentWidth) - Rect.Top);
                image.SetPixel(x, y, false);
            }
        return image;
    }

    public uint Perimeter(ClustersView parent) => (uint)Shape.ImageBoundaryList(ToImage(parent)).Count;
    public Shape ToShape(ClustersView parent) => Shape.From(ToImage(parent));

    /// <summary>Traces this cluster's component contours in absolute source coordinates.</summary>
    public CompoundPath ToCompoundPath(ClustersView parent, bool hole, PathSimplifyMode mode,
        double cornerThreshold, double lengthThreshold, int maxIterations, double spliceThreshold)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var result = new CompoundPath();
        foreach (var cluster in ToImageWithHole(parent.Width, hole).ToClusters(diagonal: false).Items)
        {
            var offset = new PointI32(
                RustArithmetic.AddI32(Rect.Left, cluster.Rect.Left),
                RustArithmetic.AddI32(Rect.Top, cluster.Rect.Top));
            result.Append(Cluster.ImageToCompoundPath(offset, cluster.ToBinaryImage(), mode,
                cornerThreshold, lengthThreshold, maxIterations, spliceThreshold));
        }
        return result;
    }

    public CompoundPath ToCompoundPath(ClustersView parent,bool hole,PathSimplifyMode mode,
        double cornerThreshold,double lengthThreshold,nuint maxIterations,double spliceThreshold)
    {
        ArgumentNullException.ThrowIfNull(parent);
        var result=new CompoundPath();
        foreach(var cluster in ToImageWithHole(parent.Width,hole).ToClusters(diagonal:false).Items)
        {
            var offset=new PointI32(
                RustArithmetic.AddI32(Rect.Left,cluster.Rect.Left),
                RustArithmetic.AddI32(Rect.Top,cluster.Rect.Top));
            result.Append(Cluster.ImageToCompoundPath(offset,cluster.ToBinaryImage(),mode,
                cornerThreshold,lengthThreshold,maxIterations,spliceThreshold));
        }
        return result;
    }

    public void RenderToBinaryImage(ClustersView parent, BinaryImage image)
    {
        foreach (var index in Indices) image.SetPixel((int)(index % parent.Width), (int)(index / parent.Width), true);
    }

    public void RenderToColorImage(ClustersView parent, ColorImage image) => RenderToColorImageWithColor(parent, image, ResidueColor);
    public void RenderToColorImageWithColor(ClustersView parent, ColorImage image, Color color)
    {
        foreach (var index in Indices) image.SetPixel((int)(index % parent.Width), (int)(index / parent.Width), color);
    }

    public List<ClusterIndex> Neighbours(ClustersView parent)
    {
        var neighbors = new HashSet<ClusterIndex>();
        var own = parent.GetClusterAt(Indices[0]);
        foreach (var i in Indices)
        {
            var x = i % parent.Width; var y = i / parent.Width;
            if (y > 0) Add(parent.GetClusterAt(i - parent.Width));
            if (y < parent.Height - 1) Add(parent.GetClusterAt(i + parent.Width));
            if (x > 0) Add(parent.GetClusterAt(i - 1));
            if (x < parent.Width - 1) Add(parent.GetClusterAt(i + 1));

            void Add(ClusterIndex index)
            {
                if (index.Value != 0 && index != own) neighbors.Add(index);
            }
        }
        var ordered = neighbors.ToList();
        ordered.Sort();
        return ordered;
    }
}

