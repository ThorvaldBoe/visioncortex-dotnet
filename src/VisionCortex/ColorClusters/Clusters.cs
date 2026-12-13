namespace VisionCortex.ColorClusters;

public sealed class Clusters
{
    internal Clusters(uint width, uint height, byte[] pixels, ColorCluster[] clusters, ClusterIndex[] clusterIndices, ClusterIndex[] output)
    { Width = width; Height = height; Pixels = pixels; ClusterData = clusters; ClusterIndices = clusterIndices; Output = output; }

    public uint Width { get; }
    public uint Height { get; }
    internal byte[] Pixels { get; }
    internal ColorCluster[] ClusterData { get; }
    internal ClusterIndex[] ClusterIndices { get; }
    internal ClusterIndex[] Output { get; }
    public int OutputLength => Output.Length;
    public ClustersView View() => new(Width, Height, Pixels, ClusterData, ClusterIndices, Output);
    public ColorImage TakeImage() => ColorImage.FromRgbaBytes((int)Width, (int)Height, Pixels);
}

public sealed class ClustersView : IReadOnlyCollection<ColorCluster>
{
    internal ClustersView(uint width, uint height, byte[] pixels, ColorCluster[] clusters, ClusterIndex[] clusterIndices, IReadOnlyList<ClusterIndex> output)
    { Width = width; Height = height; Pixels = pixels; ClusterData = clusters; ClusterIndices = clusterIndices; Output = output; }

    public uint Width { get; }
    public uint Height { get; }
    public IReadOnlyList<byte> Pixels { get; }
    internal ColorCluster[] ClusterData { get; }
    public IReadOnlyList<ClusterIndex> ClusterIndices { get; }
    public IReadOnlyList<ClusterIndex> Output { get; }
    public int Count => Output.Count;
    public ColorCluster GetCluster(ClusterIndex index) => ClusterData[index.Value];
    public ClusterIndex GetClusterAtPoint(PointI32 point) => GetClusterAt(checked((uint)(point.Y * (int)Width + point.X)));
    public ClusterIndex GetClusterAt(uint index) => ClusterIndices[checked((int)index)];

    public Color? GetPixel(int x, int y)
    {
        if (x < 0 || y < 0 || (uint)x >= Width) return null;
        var index = (ulong)(uint)y * Width + (uint)x;
        return index <= uint.MaxValue ? GetPixelAtIndex((uint)index) : null;
    }
    public Color? GetPixelAtIndex(uint index)
    {
        var offset = (ulong)index * 4;
        return offset + 3 < (ulong)Pixels.Count
            ? new(Pixels[(int)offset], Pixels[(int)offset + 1], Pixels[(int)offset + 2], Pixels[(int)offset + 3])
            : null;
    }

    public ColorImage ToColorImage()
    {
        var image = new ColorImage((int)Width, (int)Height);
        for (var i = Output.Count - 1; i >= 0; i--) GetCluster(Output[i]).RenderToColorImage(this, image);
        return image;
    }
    public IEnumerator<ColorCluster> GetEnumerator()
    {
        foreach (var index in Output) yield return GetCluster(index);
    }
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}

