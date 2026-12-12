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
        Assert.Equal(2,a.DiffAndCount(b));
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
        Assert.Equal(expected + "\n", Shape.ErodeInterior(fill, 2).ToString());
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
}
