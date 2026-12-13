using Xunit;

namespace VisionCortex.Tests;

public sealed class PathGridParityTests
{
    [Fact]
    public void Exhaustive_small_and_seeded_larger_binary_masks_match_pinned_contours_and_failures()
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
                    CompoundPath compound;
                    try
                    {
                        compound = cluster.ToCompoundPath(PathSimplifyMode.None);
                    }
                    catch (Exception)
                    {
                        line += " panic";
                        lines.Add(line);
                        continue;
                    }

                    line += $" paths={compound.Paths.Count}";
                    foreach (var element in compound.Paths)
                    {
                        var path = Assert.IsType<CompoundPathElement.IntegerPath>(element).Value;
                        line += " [" + string.Join(';', path.Path.Select(point => $"{point.X},{point.Y}")) + "]";
                    }
                    lines.Add(line);
                }
            }
        }

        var state = 0xC0FFEEUL ^ 0x9E3779B97F4A7C15UL;
        for (var testCase = 0; testCase < 64; testCase++)
        {
            var width = 4 + testCase % 6;
            var height = 4 + testCase * 7 % 5;
            var density = new ulong[] { 5, 9, 13 }[testCase % 3];
            var image = new BinaryImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                state = unchecked(state * 6364136223846793005UL + 1442695040888963407UL);
                image.SetPixel(x, y, (state >> 60) < density);
            }

            foreach (var diagonal in new[] { false, true })
            {
                var clusters = image.ToClusters(diagonal);
                lines.Add($"[random={testCase:00} size={width}x{height} diagonal={(diagonal ? 8 : 4)}] clusters={clusters.Count}");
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

        var topologies = new (string Name, string Mask)[]
        {
            ("adjacent-holes", "***********\n*---------*\n*-**-**---*\n*-**-**---*\n*---------*\n*-*-------*\n*---------*\n***********\n"),
            ("diagonal-touch-holes", "*********\n*-------*\n*-**----*\n*--**---*\n*-------*\n*---**--*\n*----**-*\n*-------*\n*********\n"),
            ("one-pixel-bridges", "***********\n*----*----*\n*----*----*\n***********\n*----*----*\n*----*----*\n***********\n"),
            ("edge-notches", "***-******\n**--******\n**********\n******--**\n******-***\n**********\n"),
            ("thin-corridor-and-cavity", "***********\n*---------*\n*-*******-*\n*-*-----*-*\n*-*-----*-*\n*-*******-*\n*----*----*\n*----*----*\n***********\n"),
            ("diagonal-spurs", "*----------\n-**--------\n--**-------\n---********\n---*------*\n---*------*\n---********\n-----------\n*****------\n*---*------\n*****------\n")
        };
        foreach (var (name, mask) in topologies)
        {
            var image = BinaryImage.FromString(mask);
            foreach (var diagonal in new[] { false, true })
            {
                var clusters = image.ToClusters(diagonal);
                lines.Add($"[topology={name} diagonal={(diagonal ? 8 : 4)}] clusters={clusters.Count}");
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
