using Xunit;

namespace VisionCortex.Tests;

public sealed class ShapeOperationsTests
{
    [Fact]
    public void Binary_set_operations_and_diff_count_match_pinned_examples()
    {
        var a=BinaryImage.FromString("*-*\n-*-\n");
        var b=BinaryImage.FromString("--*\n**-\n");
        Assert.Equal("*--\n*--\n",a.Diff(b).ToString());
        Assert.Equal("*-*\n**-\n",a.Union(b).ToString());
        Assert.Equal("--*\n-*-\n",a.Intersect(b).ToString());
        Assert.Equal((nuint)2,a.DiffAndCount(b));
        Assert.Equal(12u, BinaryImage.Popcount(0xF0F0000Fu));
        Assert.Throws<ArgumentException>(()=>a.Diff(new BinaryImage(1,1)));
    }

    [Fact]
    public void Erode_interior_keeps_requested_boundary_layers()
    {
        var solid3=BinaryImage.FromString("***\n***\n***\n");
        Assert.Equal("***\n*-*\n***\n",Shape.ErodeInterior(solid3,1).ToString());
        Assert.Equal("---\n---\n---\n",Shape.ErodeInterior(solid3,0).ToString());
        Assert.Equal(solid3.ToString(),Shape.ErodeInterior(solid3,5).ToString());
        var line=BinaryImage.FromString("*****\n");
        Assert.Equal(line.ToString(),Shape.ErodeInterior(line,3).ToString());
    }

    [Fact]
    public void Erode_two_layers_of_filled_five_square_removes_only_center()
    {
        var image=BinaryImage.FromString("*****\n*****\n*****\n*****\n*****\n");
        Assert.Equal("*****\n*****\n**-**\n*****\n*****\n",Shape.ErodeInterior(image,2).ToString());
    }

    [Fact]
    public void Erode_two_layers_matches_the_complete_pinned_32_square_star_fixture()
    {
        var fill = BinaryImage.FromString("""
--------------------------------
--------------------------------
--------------------------------
--------------------------------
---------------**---------------
---------------**---------------
--------------****--------------
--------------****--------------
-------------*****--------------
-------------******-------------
-------------******-------------
------------********------------
---**************************---
----************************----
-----**********************-----
------********************------
-------******************-------
---------**************---------
----------************----------
----------************----------
---------**************---------
---------**************---------
---------**************---------
---------******--******---------
---------*****----*****---------
--------****--------****--------
--------**------------**--------
--------*--------------*--------
--------------------------------
--------------------------------
--------------------------------
--------------------------------
""");
        var expected = """
--------------------------------
--------------------------------
--------------------------------
--------------------------------
---------------**---------------
---------------**---------------
--------------****--------------
--------------****--------------
-------------**-**--------------
-------------**--**-------------
-------------**--**-------------
------------**----**------------
---**********------**********---
----********--------********----
-----**------------------**-----
------***--------------***------
-------***------------***-------
---------**----------**---------
----------**--------**----------
----------**--------**----------
---------**----------**---------
---------**----**----**---------
---------**---****---**---------
---------**-***--***-**---------
---------*****----*****---------
--------****--------****--------
--------**------------**--------
--------*--------------*--------
--------------------------------
--------------------------------
--------------------------------
--------------------------------
""";
        Assert.Equal(expected.Replace("\r\n", "\n") + "\n", Shape.ErodeInterior(fill, 2).ToString());
    }

    [Fact]
    public void Erode_handles_empty_dimensions_and_excessive_depth_like_pinned_rust()
    {
        foreach (var (width, height) in new[] { (0, 0), (0, 3), (3, 0) })
        {
            var empty = new BinaryImage(width, height);
            var result = Shape.ErodeInterior(empty, int.MaxValue);
            Assert.Equal(width, result.Width);
            Assert.Equal(height, result.Height);
            Assert.Equal(new string('\n', height), result.ToString());
        }

        var solid = BinaryImage.FromString("*****\n*****\n*****\n*****\n*****\n");
        Assert.Equal(solid.ToString(), Shape.ErodeInterior(solid, int.MaxValue).ToString());
    }

    [Fact]
    public void Erode_matches_complete_pinned_outputs_for_a_seeded_mixed_mask_at_every_depth()
    {
        var image = new BinaryImage(29, 23);
        uint state = 0x51A7_2026;
        for (var y = 0; y < 23; y++)
        for (var x = 0; x < 29; x++)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            image.SetPixel(x, y, (state & 7) < 4);
        }
        for (var y = 3; y < 10; y++)
        for (var x = 3; x < 12; x++) image.SetPixel(x, y, true);
        for (var x = 17; x < 27; x++) image.SetPixel(x, 4, true);
        for (var y = 14; y < 21; y++)
        for (var x = 20; x < 27; x++) image.SetPixel(x, y, true);

        var lines = new List<string> { $"input\n{image}" };
        foreach (var depth in new[] { 0, 1, 2, 3, 6, 23, int.MaxValue })
            lines.Add($"depth={depth}\n{Shape.ErodeInterior(image, depth)}");
        lines.Add($"depth={nuint.MaxValue}\n{Shape.ErodeInterior(image, nuint.MaxValue)}");
        var structured = new (string Name, string Mask)[]
        {
            ("nested-ring", "*********\n*-------*\n*-*****-*\n*-*---*-*\n*-*---*-*\n*-*---*-*\n*-*****-*\n*-------*\n*********\n"),
            ("checkerboard", "*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n*-*-*-*-*\n-*-*-*-*-\n"),
            ("narrow-bridges", "-----------\n---*****---\n---*---*---\n***********\n---*---*---\n---*****---\n-----------\n"),
            ("edge-touching-stairs", "*****------\n-****------\n--***------\n---**-*****\n----*-*---*\n------*****\n-----------\n")
        };
        foreach (var (name, mask) in structured)
        {
            var structuredImage = BinaryImage.FromString(mask);
            lines.Add($"structured={name}\n{structuredImage}");
            foreach (var depth in new[] { 0, 1, 2, 4, int.MaxValue })
                lines.Add($"structured={name} depth={depth}\n{Shape.ErodeInterior(structuredImage, depth)}");
        }

        var largeFilled = new BinaryImage(129, 97);
        for (var y = 0; y < largeFilled.Height; y++)
        for (var x = 0; x < largeFilled.Width; x++) largeFilled.SetPixel(x, y, true);
        lines.Add($"large-filled=129x97\n{largeFilled}");
        foreach (var depth in new[] { 1, 8, 40, int.MaxValue })
            lines.Add($"large-filled depth={depth}\n{Shape.ErodeInterior(largeFilled, depth)}");

        var largeMixed = new BinaryImage(257, 193);
        var largeState = 0x7A11_C0DEu;
        for (var y = 0; y < largeMixed.Height; y++)
        for (var x = 0; x < largeMixed.Width; x++)
        {
            largeState ^= largeState << 13;
            largeState ^= largeState >> 17;
            largeState ^= largeState << 5;
            largeMixed.SetPixel(x, y, (largeState & 7) < 4);
        }
        for (var y = 40; y < 153; y++)
        for (var x = 80; x < 177; x++) largeMixed.SetPixel(x, y, true);
        for (var x = 0; x < largeMixed.Width; x++) largeMixed.SetPixel(x, 10, true);
        lines.Add($"large-mixed=257x193\n{largeMixed}");
        foreach (var depth in new[] { 0, 1, 2, 8, 32, 193, int.MaxValue })
            lines.Add($"large-mixed depth={depth}\n{Shape.ErodeInterior(largeMixed, depth)}");

        var largerMixed = new BinaryImage(513, 385);
        var largerState = 0x19D3_5B7Fu;
        for (var y = 0; y < largerMixed.Height; y++)
        for (var x = 0; x < largerMixed.Width; x++)
        {
            largerState ^= largerState << 13;
            largerState ^= largerState >> 17;
            largerState ^= largerState << 5;
            largerMixed.SetPixel(x, y, (largerState & 7) < 4);
        }
        for (var y = 60; y < 320; y++)
        for (var x = 100; x < 410; x++) largerMixed.SetPixel(x, y, true);
        for (var x = 0; x < largerMixed.Width; x++) largerMixed.SetPixel(x, 20, true);
        lines.Add($"larger-mixed=513x385\n{largerMixed}");
        foreach (var depth in new[] { 0, 1, 2, 16, 64, 192, int.MaxValue })
            lines.Add($"larger-mixed depth={depth}\n{Shape.ErodeInterior(largerMixed, depth)}");

        var megapixelFrame = new BinaryImage(1024, 1024);
        for (var x = 0; x < 1024; x++)
        {
            megapixelFrame.SetPixel(x, 0, true);
            megapixelFrame.SetPixel(x, 1023, true);
        }
        for (var y = 0; y < 1024; y++)
        {
            megapixelFrame.SetPixel(0, y, true);
            megapixelFrame.SetPixel(1023, y, true);
        }
        lines.Add($"megapixel-frame=1024x1024\n{megapixelFrame}");
        foreach (var depth in new[] { 0, 1, 2, int.MaxValue })
            lines.Add($"megapixel-frame depth={depth}\n{Shape.ErodeInterior(megapixelFrame, depth)}");

        var largeAreaFrame = new BinaryImage(2048, 2048);
        for (var x = 0; x < 2048; x++)
        {
            largeAreaFrame.SetPixel(x, 0, true);
            largeAreaFrame.SetPixel(x, 2047, true);
        }
        for (var y = 0; y < 2048; y++)
        {
            largeAreaFrame.SetPixel(0, y, true);
            largeAreaFrame.SetPixel(2047, y, true);
        }
        lines.Add($"large-area-frame=2048x2048\n{largeAreaFrame}");
        foreach (var depth in new[] { 0, 1, 2, int.MaxValue })
            lines.Add($"large-area-frame depth={depth}\n{Shape.ErodeInterior(largeAreaFrame, depth)}");

        var aboveLargeAreaFrame = new BinaryImage(2049, 2049);
        for (var x = 0; x < 2049; x++)
        {
            aboveLargeAreaFrame.SetPixel(x, 0, true);
            aboveLargeAreaFrame.SetPixel(x, 2048, true);
        }
        for (var y = 0; y < 2049; y++)
        {
            aboveLargeAreaFrame.SetPixel(0, y, true);
            aboveLargeAreaFrame.SetPixel(2048, y, true);
        }
        lines.Add($"large-area-frame=2049x2049\n{aboveLargeAreaFrame}");
        foreach (var depth in new[] { 0, 1, 2, int.MaxValue })
            lines.Add($"large-area-frame depth={depth}\n{Shape.ErodeInterior(aboveLargeAreaFrame, depth)}");

        var largerAreaFrame = new BinaryImage(2304, 2304);
        for (var x = 0; x < 2304; x++)
        {
            largerAreaFrame.SetPixel(x, 0, true);
            largerAreaFrame.SetPixel(x, 2303, true);
        }
        for (var y = 0; y < 2304; y++)
        {
            largerAreaFrame.SetPixel(0, y, true);
            largerAreaFrame.SetPixel(2303, y, true);
        }
        lines.Add($"large-area-frame=2304x2304\n{largerAreaFrame}");
        foreach (var depth in new[] { 0, 1, 2, int.MaxValue })
            lines.Add($"large-area-frame depth={depth}\n{Shape.ErodeInterior(largerAreaFrame, depth)}");

        var wideLine = new BinaryImage(65_536, 1);
        var wideState = 0xA17E_5EEDu;
        for (var x = 0; x < 65_536; x++)
        {
            wideState ^= wideState << 13;
            wideState ^= wideState >> 17;
            wideState ^= wideState << 5;
            wideLine.SetPixel(x, 0, (wideState & 3) != 0);
        }
        lines.Add($"wide-line=65536x1\n{wideLine}");
        foreach (var depth in new[] { 0, 1, 2, int.MaxValue })
            lines.Add($"wide-line depth={depth}\n{Shape.ErodeInterior(wideLine, depth)}");

        foreach (var (width, height) in new[] { (nuint.MaxValue, (nuint)0), ((nuint)0, nuint.MaxValue) })
        {
            var empty = new BinaryImage(width, height);
            lines.Add($"native-empty={width}x{height}");
            foreach (var depth in new[] { (nuint)0, (nuint)1, nuint.MaxValue })
            {
                var eroded = Shape.ErodeInterior(empty, depth);
                lines.Add($"native-empty depth={depth} dims={eroded.WidthUSize}x{eroded.HeightUSize}");
            }
        }

        foreach (var (width, height) in new[] { (0, 0), (0, 5), (6, 0), (1, 1), (1, 9), (9, 1), (2, 13), (13, 2), (3, 3), (4, 7), (7, 4), (17, 11), (41, 5), (5, 41) })
        {
            var generated = new BinaryImage(width, height);
            var generatedState = 0xC0FF_EE11u ^ (uint)width ^ ((uint)height << 16);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                generatedState ^= generatedState << 13;
                generatedState ^= generatedState >> 17;
                generatedState ^= generatedState << 5;
                generated.SetPixel(x, y, (generatedState & 3) != 0);
            }
            lines.Add($"generated={width}x{height}\n{generated}");
            foreach (var depth in new[] { 0, 1, 2, Math.Max(width, height), width + height + 1, int.MaxValue })
                lines.Add($"generated={width}x{height} depth={depth}\n{Shape.ErodeInterior(generated, depth)}");
        }

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Shape", "morphology-full-output.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
