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

    [Fact]
    public void Average_shape_full_processor_state_and_circle_square_match_pinned_outputs()
    {
        static string Mask(BinaryImage? image) => image is null
            ? "none"
            : image.ToString().Replace("\r", "").Replace('\n', '/').TrimEnd('/');

        var lines = new List<string>();
        var from = BinaryImage.FromString("***\n***\n***\n");
        var to = BinaryImage.FromString("---\n-*-\n---\n");
        lines.Add($"between|center|{Mask(AverageShape.AverageShapeBetween(from, to))}");
        lines.Add($"between|disconnected|{Mask(AverageShape.AverageShapeBetween(BinaryImage.FromString("*--\n"), BinaryImage.FromString("--*\n")))}");
        lines.Add($"between|nested|{Mask(AverageShape.AverageShapeBetween(
            BinaryImage.FromString("-------\n--***--\n--***--\n--***--\n-------\n"),
            BinaryImage.FromString("-------\n-*****-\n-*****-\n-*****-\n-------\n")))}");
        lines.Add($"between|empty|{Mask(AverageShape.AverageShapeBetween(new BinaryImage(0, 0), new BinaryImage(0, 0)))}");
        lines.Add($"between|identical|{Mask(AverageShape.AverageShapeBetween(BinaryImage.FromString("-**-\n-**-\n"), BinaryImage.FromString("-**-\n-**-\n")))}");

        string mismatchOutcome;
        try
        {
            AverageShape.AverageShapeBetween(BinaryImage.FromString("**\n"), BinaryImage.FromString("**\n**\n"));
            mismatchOutcome = "returned";
        }
        catch
        {
            mismatchOutcome = "panic";
        }
        lines.Add($"between|mismatched-dimensions|{mismatchOutcome}");

        var rejected = new AverageShape();
        var rejectedInit = rejected.Init(BinaryImage.FromString("*--\n"), BinaryImage.FromString("--*\n"));
        lines.Add($"rejected-processor|init={rejectedInit.ToString().ToLowerInvariant()}|result={Mask(rejected.Result())}");

        var processor = new AverageShape();
        var initialized = processor.Init(from, to);
        var ticks = new List<string>();
        for (var i = 0; i < 8; i++)
        {
            var done = processor.Tick();
            ticks.Add(done.ToString().ToLowerInvariant());
            if (done) break;
        }
        lines.Add($"processor|init={initialized.ToString().ToLowerInvariant()}|ticks={string.Join(',', ticks)}|result={Mask(processor.Result())}");

        processor.Reset();
        var resetTicks = new List<string>();
        for (var i = 0; i < 8; i++)
        {
            var done = processor.Tick();
            resetTicks.Add(done.ToString().ToLowerInvariant());
            if (done) break;
        }
        lines.Add($"processor-reset|ticks={string.Join(',', resetTicks)}|result={Mask(processor.Result())}");

        var standard = new AverageShape();
        standard.InitCircleSquare();
        var standardImage = standard.Result();
        lines.Add($"circle-square|{standardImage.Width}x{standardImage.Height}|{Mask(standardImage)}");

        var actual = string.Join('\n', lines) + "\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "AverageShape", "full-output.snap")).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);
    }
}
