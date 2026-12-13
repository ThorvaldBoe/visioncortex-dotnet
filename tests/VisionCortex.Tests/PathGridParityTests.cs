using Xunit;

namespace VisionCortex.Tests;

public sealed class PathGridParityTests
{
    [Fact]
    public void Every_three_by_three_binary_mask_matches_pinned_cluster_contours_and_failures()
    {
        var lines = new List<string>();
        for (var mask = 0; mask < 512; mask++)
        {
            var image = new BinaryImage(3, 3);
            for (var index = 0; index < 9; index++)
                image.SetPixel(index % 3, index / 3, (mask & (1 << index)) != 0);

            foreach (var diagonal in new[] { false, true })
            {
                var clusters = image.ToClusters(diagonal);
                lines.Add($"[mask={mask:x3} diagonal={(diagonal ? 8 : 4)}] clusters={clusters.Count}");
                for (var index = 0; index < clusters.Count; index++)
                {
                    var cluster = clusters[index];
                    var rect = cluster.Rect;
                    var line = $"cluster={index} size={cluster.Size} rect={rect.Left},{rect.Top},{rect.Right},{rect.Bottom}";
                    try
                    {
                        var compound = cluster.ToCompoundPath(PathSimplifyMode.None);
                        line += $" paths={compound.Paths.Count}";
                        foreach (var element in compound.Paths)
                        {
                            var path = Assert.IsType<CompoundPathElement.IntegerPath>(element).Value;
                            line += " [" + string.Join(';', path.Path.Select(point => $"{point.X},{point.Y}")) + "]";
                        }
                    }
                    catch (Exception)
                    {
                        line += " panic";
                    }
                    lines.Add(line);
                }
            }
        }

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Paths", "grid-cases.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
