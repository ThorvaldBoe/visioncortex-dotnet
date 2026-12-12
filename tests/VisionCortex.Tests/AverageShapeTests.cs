using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class AverageShapeTests
{
    [Fact]
    public void AverageShapeBetweenMatchesPinnedThreeByThreeFixture()
    {
        var from = BinaryImage.FromString("***\n***\n***\n");
        var to = BinaryImage.FromString("---\n-*-\n---\n");
        var result = AverageShape.AverageShapeBetween(from, to);
        Assert.NotNull(result);
        Assert.Equal("-*-\n***\n-*-\n", result!.ToString());
    }

    [Fact]
    public void IncrementalProcessorTickAndResultFollowSameStateMachine()
    {
        var from = BinaryImage.FromString("***\n***\n***\n");
        var to = BinaryImage.FromString("---\n-*-\n---\n");
        var processor = new AverageShape();
        Assert.True(processor.Init(from, to));
        Assert.False(processor.Tick());
        Assert.False(processor.Tick());
        Assert.True(processor.Tick());
        Assert.Equal("-*-\n***\n-*-\n", processor.Result().ToString());
    }

    [Fact]
    public void DisconnectedOverlapAndUnionReturnNoAverage()
    {
        var from = BinaryImage.FromString("*--\n");
        var to = BinaryImage.FromString("--*\n");
        Assert.Null(AverageShape.AverageShapeBetween(from, to));
    }
}
