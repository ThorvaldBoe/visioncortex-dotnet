namespace VisionCortex;

/// <summary>Connected set of foreground pixels in absolute source coordinates.</summary>
public sealed class Cluster
{
    public List<PointI32> Points { get; } = [];
    public BoundingRect Rect { get; internal set; }
    public nuint Size => (nuint)Points.Count;
    public IEnumerable<PointI32> Iterate() => Points;
    public List<PointI32> Boundary() => Shape.ImageBoundaryList(ToBinaryImage());

    public void Add(PointI32 point)
    {
        Points.Add(point);
        var rect = Rect;
        rect.AddXY(point.X, point.Y);
        Rect = rect;
    }
    public void Offset(PointI32 offset)
    {
        for (var i = 0; i < Points.Count; i++) Points[i] += offset;
        var rect = Rect;
        rect.Translate(offset);
        Rect = rect;
    }

    /// <summary>Recursively splits narrow three-pixel bridges when every resulting piece has at least five pixels.</summary>
    public static Clusters BreakCluster(Cluster cluster)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        var output = new Clusters();
        BreakClusterRecursive(cluster, output);
        return output;
    }

    public static void BreakClusterRecursive(Cluster cluster, Clusters output)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        ArgumentNullException.ThrowIfNull(output);
        const int breakAtLeast = 5;
        var image = cluster.ToBinaryImage();
        var broke = false;
        if (image.Width >= 2 && image.Height >= 3)
        {
            for (var y = 0; y <= image.Height - 3 && !broke; y++)
            for (var x = 0; x <= image.Width - 2; x++)
            {
                if (image.GetPixel(x, y) == image.GetPixel(x + 1, y)
                    || !image.GetPixel(x, y + 1) || !image.GetPixel(x + 1, y + 1)
                    || image.GetPixel(x, y + 2) == image.GetPixel(x + 1, y + 2)
                    || image.GetPixel(x, y) != image.GetPixel(x + 1, y + 2))
                    continue;

                if (x < image.Width - 2 && image.GetPixel(x + 2, y + 1))
                {
                    image.SetPixel(x + 1, y + 1, false);
                    broke = true;
                    break;
                }
                if (x > 0 && image.GetPixel(x - 1, y + 1))
                {
                    image.SetPixel(x, y + 1, false);
                    broke = true;
                    break;
                }
            }
        }

        var pieces = image.ToClusters(diagonal: false);
        if (broke && pieces.Items.Min(static piece => piece.Size) < (nuint)breakAtLeast) broke = false;
        if (!broke)
        {
            output.AddCluster(cluster);
            return;
        }

        foreach (var piece in pieces.Items)
        {
            piece.Offset(new(cluster.Rect.Left, cluster.Rect.Top));
            BreakClusterRecursive(piece, output);
        }
    }

    public BinaryImage ToBinaryImage()
    {
        var image = new BinaryImage(Rect.Width, Rect.Height);
        foreach (var p in Points) image.SetPixel(p.X - Rect.Left, p.Y - Rect.Top, true);
        return image;
    }

    public CompoundPath ToCompoundPath(PathSimplifyMode mode = PathSimplifyMode.None,double cornerThreshold=0,double segmentLength=0,int maxIterations=0,double spliceThreshold=0) =>
        ImageToCompoundPath(new PointI32(Rect.Left, Rect.Top), ToBinaryImage(), mode,cornerThreshold,segmentLength,maxIterations,spliceThreshold);

    public CompoundPath ToCompoundPath(PathSimplifyMode mode,double cornerThreshold,double segmentLength,nuint maxIterations,double spliceThreshold) =>
        ImageToCompoundPath(new PointI32(Rect.Left, Rect.Top), ToBinaryImage(), mode,cornerThreshold,segmentLength,maxIterations,spliceThreshold);

    public static CompoundPath ImageToCompoundPath(PointI32 offset, BinaryImage image, PathSimplifyMode mode = PathSimplifyMode.None,double cornerThreshold=0,double segmentLength=0,int maxIterations=0,double spliceThreshold=0)
    {
        var result = new CompoundPath();
        if(mode==PathSimplifyMode.Spline)
        {
            foreach(var spline in ImageToSplines(image,cornerThreshold,segmentLength,maxIterations,spliceThreshold))
            {
                spline.Offset(new(offset.X,offset.Y));result.AddSpline(spline);
            }
            return result;
        }
        foreach (var path in ImageToPaths(image, mode)) result.AddPathI32(path);
        foreach (var element in result.Paths)
            if (element is CompoundPathElement.IntegerPath path) path.Value.Offset(offset);
        return result;
    }

    public static CompoundPath ImageToCompoundPath(PointI32 offset,BinaryImage image,PathSimplifyMode mode,double cornerThreshold,double segmentLength,nuint maxIterations,double spliceThreshold)
    {
        var result=new CompoundPath();
        if(mode==PathSimplifyMode.Spline)
        {
            foreach(var spline in ImageToSplines(image,cornerThreshold,segmentLength,maxIterations,spliceThreshold))
            {
                spline.Offset(new(offset.X,offset.Y));result.AddSpline(spline);
            }
            return result;
        }
        foreach(var path in ImageToPaths(image,mode))result.AddPathI32(path);
        foreach(var element in result.Paths)
            if(element is CompoundPathElement.IntegerPath path)path.Value.Offset(offset);
        return result;
    }

    public static List<PathI32> ImageToPaths(BinaryImage image, PathSimplifyMode mode = PathSimplifyMode.None)
    {
        if (mode == PathSimplifyMode.Spline) throw new ArgumentException("ImageToPaths supports integer path modes only.", nameof(mode));
        var boundaries = new List<(BinaryImage Image, PointI32 Offset)> { (image.Clone(), new(0, 0)) };
        foreach (var hole in image.Negative().ToClusters(false).Items)
        {
            if (hole.Rect.Left == 0 || hole.Rect.Top == 0 || hole.Rect.Right == image.Width || hole.Rect.Bottom == image.Height) continue;
            foreach (var p in hole.Points) boundaries[0].Image.SetPixel(p.X, p.Y, true);
            boundaries.Add((hole.ToBinaryImage(), new(hole.Rect.Left, hole.Rect.Top)));
        }
        var paths = new List<PathI32>();
        for (var i = 0; i < boundaries.Count; i++)
        {
            var path = PathI32.ImageToPath(boundaries[i].Image, i == 0, mode);
            path.Offset(boundaries[i].Offset);
            if (!path.IsEmpty) paths.Add(path);
        }
        return paths;
    }

    public static List<Spline> ImageToSplines(BinaryImage image,double cornerThreshold,double segmentLength,int maxIterations,double spliceThreshold)
    {
        const double outsetRatio=8.0;
        var boundaries=new List<(BinaryImage Image,PointI32 Offset)>{(image.Clone(),new(0,0))};
        foreach(var hole in image.Negative().ToClusters(false).Items)
        {
            if(hole.Rect.Left==0||hole.Rect.Top==0||hole.Rect.Right==image.Width||hole.Rect.Bottom==image.Height)continue;
            foreach(var p in hole.Points)boundaries[0].Image.SetPixel(p.X,p.Y,true);
            boundaries.Add((hole.ToBinaryImage(),new(hole.Rect.Left,hole.Rect.Top)));
        }
        var result=new List<Spline>();
        for(var i=0;i<boundaries.Count;i++)
        {
            var spline=Spline.FromImage(boundaries[i].Image,i==0,cornerThreshold,outsetRatio,segmentLength,maxIterations,spliceThreshold);
            spline.Offset(new(boundaries[i].Offset.X,boundaries[i].Offset.Y));if(!spline.IsEmpty)result.Add(spline);
        }
        return result;
    }

    public static List<Spline> ImageToSplines(BinaryImage image,double cornerThreshold,double segmentLength,nuint maxIterations,double spliceThreshold)
    {
        const double outsetRatio=8.0;
        var boundaries=new List<(BinaryImage Image,PointI32 Offset)>{(image.Clone(),new(0,0))};
        foreach(var hole in image.Negative().ToClusters(false).Items)
        {
            if(hole.Rect.Left==0||hole.Rect.Top==0||hole.Rect.Right==image.Width||hole.Rect.Bottom==image.Height)continue;
            foreach(var p in hole.Points)boundaries[0].Image.SetPixel(p.X,p.Y,true);
            boundaries.Add((hole.ToBinaryImage(),new(hole.Rect.Left,hole.Rect.Top)));
        }
        var result=new List<Spline>();
        for(var i=0;i<boundaries.Count;i++)
        {
            var spline=Spline.FromImage(boundaries[i].Image,i==0,cornerThreshold,outsetRatio,segmentLength,maxIterations,spliceThreshold);
            spline.Offset(new(boundaries[i].Offset.X,boundaries[i].Offset.Y));if(!spline.IsEmpty)result.Add(spline);
        }
        return result;
    }
}

public sealed class Clusters
{
    private readonly List<Cluster> _clusters = [];
    public IReadOnlyList<Cluster> Items => _clusters;
    public BoundingRect Rect { get; internal set; }
    public int Count => _clusters.Count;
    public nuint Len() => (nuint)_clusters.Count;
    public bool IsEmpty => _clusters.Count == 0;
    public Cluster this[int index] => _clusters[index];
    public Cluster GetCluster(int index) => _clusters[index];
    public Cluster GetCluster(nuint index) => _clusters[checked((int)index)];
    public IEnumerable<Cluster> Iterate() => _clusters;
    public void AddCluster(Cluster cluster) { var rect = Rect; rect.Merge(cluster.Rect); Rect = rect; _clusters.Add(cluster); }
    internal void AddRange(IEnumerable<Cluster> clusters) { foreach (var cluster in clusters) AddCluster(cluster); }
}

public sealed partial class BinaryImage
{
    /// <summary>Groups set pixels with the upstream scanline algorithm and tie-breaking order.</summary>
    public Clusters ToClusters(bool diagonal = false)
    {
        var pixelCount = RustArithmetic.MultiplyNUInt(WidthUSize, HeightUSize);
        if (pixelCount > uint.MaxValue) throw new ArgumentOutOfRangeException(nameof(pixelCount), "Image is too large to cluster.");

        var clusters = new List<Cluster>();
        var bounds = new BoundingRect();
        var labels = new uint[checked((int)pixelCount)];
        uint nextLabel = 0;

        bool Pixel(int x, int y) => GetPixelSafe(x, y);
        uint Label(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height ? labels[y * Width + x] : 0;
        void Merge(uint from, uint to)
        {
            var source = clusters[checked((int)from)];
            var target = clusters[checked((int)to)];
            foreach (var point in source.Points) labels[point.Y * Width + point.X] = to;
            target.Points.AddRange(source.Points);
            target.Rect = MergeRects(target.Rect, source.Rect);
            source.Points.Clear();
        }

        for (var y = 0; y < Height; y++)
        for (var x = 0; x < Width; x++)
        {
            var current = Pixel(x, y);
            var up = Pixel(x, y - 1);
            var left = Pixel(x - 1, y);
            var upLeft = Pixel(x - 1, y - 1);
            var labelUp = y > 0 ? Label(x, y - 1) : 0;
            var labelLeft = x > 0 ? Label(x - 1, y) : 0;
            var labelUpLeft = x > 0 && y > 0 ? Label(x - 1, y - 1) : 0;

            if ((current || diagonal) && up && left && labelLeft != labelUp)
            {
                if (clusters[(int)labelLeft].Size <= clusters[(int)labelUp].Size)
                {
                    Merge(labelLeft, labelUp);
                    if (nextLabel > 0 && labelLeft == nextLabel - 1 && nextLabel == clusters.Count) nextLabel--;
                    labelLeft = labelUp;
                }
                else
                {
                    Merge(labelUp, labelLeft);
                    labelUp = labelLeft;
                }
            }

            if (!current) continue;
            bounds.AddXY(x, y);
            var point = new PointI32(x, y);
            if (up)
            {
                labels[y * Width + x] = labelUp;
                clusters[(int)labelUp].Add(point);
            }
            else if (left)
            {
                labels[y * Width + x] = labelLeft;
                clusters[(int)labelLeft].Add(point);
            }
            else if (upLeft && diagonal)
            {
                labels[y * Width + x] = labelUpLeft;
                clusters[(int)labelUpLeft].Add(point);
            }
            else
            {
                var cluster = new Cluster();
                cluster.Add(point);
                if (nextLabel < clusters.Count) clusters[(int)nextLabel] = cluster;
                else clusters.Add(cluster);
                labels[y * Width + x] = nextLabel++;
            }
        }

        var result = new Clusters();
        result.AddRange(clusters.Where(static c => c.Size != 0));
        result.Rect = bounds;
        return result;
    }

    private static BoundingRect MergeRects(BoundingRect left, BoundingRect right) { left.Merge(right); return left; }
}
