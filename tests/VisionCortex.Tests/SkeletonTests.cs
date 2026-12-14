using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class SkeletonTests
{
    [Fact]
    public void MaximumU16SkeletonSpansMatchPinnedRustMasksAndStatistics()
    {
        var output = new List<string>();
        foreach (var (name, width, height) in new (string Name, int Width, int Height)[]
        {
            ("horizontal-max-span", ushort.MaxValue, 1),
            ("vertical-max-span", 1, ushort.MaxValue),
        })
        {
            var image = new BinaryImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++) image.SetPixel(x, y, true);
            var skeleton = image.ToSkeleton();
            output.Add($"[{name}] {skeleton.Image.Width}x{skeleton.Image.Height}");
            for (var y = 0; y < height; y++)
            {
                var row = new char[width];
                for (var x = 0; x < width; x++) row[x] = skeleton.Image.GetPixel(x, y) ? '*' : '-';
                output.Add(new string(row));
            }
            var stat = skeleton.Stat;
            output.Add($"stat={stat.Count},{stat.Mode},{stat.Median},{stat.MedianFrequency},{stat.HistogramBins},{Bits(stat.Mean)},{Bits(stat.Deviation)}");
        }

        var expected = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Skeleton", "span-boundaries.snap")).Replace("\r\n", "\n");
        Assert.Equal(expected, string.Join('\n', output) + "\n");
    }

    [Fact]
    public void Skeleton_masks_statistics_and_significance_match_pinned_rust_outputs()
    {
        var output=new List<string>();
        Emit("single",["*"],output);
        Emit("solid-3x3",["***","***","***"],output);
        Emit("donut",["*******","*-----*","*-----*","*-----*","*-----*","*-----*","*******"],output);
        Emit("asymmetric",[
            "---*****---","--*******--","-*********-","***********","*****--****",
            "*****--****","***********","--*******--","---*****---"],output);
        Emit("thin-cross",["--*--","--*--","*****","--*--","--*--"],output);
        Emit("disconnected-blocks",[
            "---------------","-***-----*****-","-***-----*****-","---------*****-",
            "---------------","---**----------","---**----------"],output);
        Emit("diagonally-touching-blocks",["**----","**----","----**","----**"],output);
        uint state = 0x5A17_2026;
        var randomRows = new string[19];
        for (var y = 0; y < randomRows.Length; y++)
        {
            var row = new char[31];
            for (var x = 0; x < row.Length; x++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                row[x] = (state & 7) < 4 ? '*' : '-';
            }
            randomRows[y] = new string(row);
        }
        Emit("seeded-random",randomRows,output);

        foreach (var density in new[] { 2, 50, 98 })
        {
            var rows = Enumerable.Range(0, 47).Select(y => new string(Enumerable.Range(0, 83)
                .Select(x => (x * 17 + y * 29 + x * y * 3) % 100 < density ? '*' : '-').ToArray())).ToArray();
            Emit($"density-{density:00}", rows, output);
        }

        var large = new BinaryImage(64, 48);
        for (var y = 2; y < 18; y++) for (var x = 2; x < 18; x++) large.SetPixel(x, y, true);
        for (var y = 3; y < 11; y++) for (var x = 25; x < 45; x++) large.SetPixel(x, y, true);
        for (var y = 23; y < 44; y++) for (var x = 4; x < 8; x++) large.SetPixel(x, y, true);
        for (var y = 27; y < 31; y++) for (var x = 20; x < 49; x++) large.SetPixel(x, y, true);
        for (var y = 34; y < 43; y++) for (var x = 54; x < 61; x++) large.SetPixel(x, y, true);
        var largeRows = Enumerable.Range(0, large.Height).Select(y =>
        {
            var row = new char[large.Width];
            for (var x = 0; x < large.Width; x++) row[x] = large.GetPixel(x, y) ? '*' : '-';
            return new string(row);
        }).ToArray();
        Emit("large-disconnected", largeRows, output);

        var larger = new BinaryImage(257, 193);
        uint largerState = 0x4C93_B1D7;
        for (var y = 0; y < larger.Height; y++)
        for (var x = 0; x < larger.Width; x++)
        {
            largerState ^= largerState << 13;
            largerState ^= largerState >> 17;
            largerState ^= largerState << 5;
            larger.SetPixel(x, y, (largerState & 7) < 4);
        }
        for (var y = 32; y < 160; y++)
        for (var x = 80; x < 177; x++) larger.SetPixel(x, y, true);
        for (var x = 0; x < larger.Width; x++) larger.SetPixel(x, 12, true);
        var largerRows = Enumerable.Range(0, larger.Height).Select(y =>
        {
            var row = new char[larger.Width];
            for (var x = 0; x < larger.Width; x++) row[x] = larger.GetPixel(x, y) ? '*' : '-';
            return new string(row);
        }).ToArray();
        Emit("larger-mixed-257x193", largerRows, output);

        var broad = new BinaryImage(512, 512);
        uint broadState = 0xA4C3_1F29;
        for (var y = 0; y < broad.Height; y++)
        for (var x = 0; x < broad.Width; x++)
        {
            broadState ^= broadState << 13;
            broadState ^= broadState >> 17;
            broadState ^= broadState << 5;
            broad.SetPixel(x, y, (broadState & 1) == 0);
        }
        for (var y = 128; y < 384; y++)
        for (var x = 128; x < 384; x++) broad.SetPixel(x, y, true);
        for (var x = 0; x < 512; x++) broad.SetPixel(x, 32, true);
        var broadRows = Enumerable.Range(0, broad.Height).Select(y =>
        {
            var row = new char[broad.Width];
            for (var x = 0; x < broad.Width; x++) row[x] = broad.GetPixel(x, y) ? '*' : '-';
            return new string(row);
        }).ToArray();
        Emit("larger-mixed-512x512", broadRows, output);

        var over512 = new char[513][];
        for (var y = 0; y < over512.Length; y++) over512[y] = Enumerable.Repeat('-', 513).ToArray();
        over512[512][512] = '*';
        Emit("single-pixel-513x513", over512.Select(static row => new string(row)).ToArray(), output);

        var solidRows = Enumerable.Repeat(new string('*', 513), 513).ToArray();
        Emit("solid-foreground-513x513", solidRows, output);

        var actual=string.Join("\n",output)+"\n";
        var fixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Skeleton","skeleton-significance.snap")).Replace("\r\n","\n");
        if(fixture!=actual)
        {
            var expectedLines=fixture.Split('\n');var actualLines=actual.Split('\n');var first=0;
            while(first<Math.Min(expectedLines.Length,actualLines.Length)&&expectedLines[first]==actualLines[first])first++;
            var expectedLine=first<expectedLines.Length?expectedLines[first]:"<end>";
            var actualLine=first<actualLines.Length?actualLines[first]:"<end>";
            Assert.Fail($"Pinned skeleton/significance output differs at line {first+1}: Rust {expectedLine}, .NET {actualLine}");
        }
    }

    private static void Emit(string name,string[] rows,List<string> output)
    {
        var image=BinaryImage.FromString(string.Join("\n",rows));var skeleton=image.ToSkeleton();
        output.Add($"[{name}]");output.Add($"size={skeleton.Image.Width}x{skeleton.Image.Height}");
        for(var y=0;y<skeleton.Image.Height;y++)
        {
            var row=new char[skeleton.Image.Width];
            for(var x=0;x<row.Length;x++)row[x]=skeleton.Image.GetPixel(x,y)?'*':'-';
            output.Add(new string(row));
        }
        var stat=skeleton.Stat;
        output.Add($"stat={stat.Count},{stat.Mode},{stat.Median},{stat.MedianFrequency},{stat.HistogramBins},{Bits(stat.Mean)},{Bits(stat.Deviation)}");
        var area=(ulong)image.Width*(ulong)image.Height;
        output.Add("significance="+string.Join(',',new uint[]{0,1,2,3,5,10,25,50,100,255,1000,uint.MaxValue}.Select(t=>$"{t}:{image.Significance(area,t)}")));
        var fullScore=image.Significance(area,uint.MaxValue);
        var transitionThresholds=new[]{fullScore==0?0:fullScore-1,fullScore,fullScore==uint.MaxValue?fullScore:fullScore+1};
        output.Add($"significance-transition={fullScore}|"+string.Join(',',transitionThresholds.Select(t=>$"{t}:{image.Significance(area,t)}")));
        var shifted=image.Clone();shifted.SetPixel(0,0,!image.GetPixel(0,0));
        output.Add($"diff-count={image.DiffAndCount(shifted)}");
        output.Add($"clustered-diff={image.ClusteredDiff(shifted)}");
        var boundary=Shape.ImageBoundaryList(image);var first=boundary.Count==0?new PointI32(-1,-1):boundary[0];
        output.Add($"boundary={boundary.Count} {first.X},{first.Y}");
    }

    private static string Bits(double value)=>unchecked((ulong)BitConverter.DoubleToInt64Bits(value)).ToString("x16");

    [Fact]
    public void SinglePixelSpeckleIsRemovedAndEmptyStatisticsAreZeroed()
    {
        var skeleton = BinaryImage.FromString("*\n").ToSkeleton();
        Assert.Equal(1, skeleton.Image.Width);
        Assert.Equal(1, skeleton.Image.Height);
        Assert.Equal("-\n", skeleton.Image.ToString());
        Assert.Equal(new SampleStat(0, 0, 0, 0, 0, 0, 0), skeleton.Stat);
    }

    [Fact]
    public void SkeletonNeverAddsPixelsOutsideForegroundAndRespectsU16SpanLimit()
    {
        var source = BinaryImage.FromString("-----\n-***-\n-***-\n-***-\n-----\n");
        var skeleton = new Shape(source).ToSkeleton();
        Assert.Equal(source.Width, skeleton.Image.Width);
        Assert.Equal(source.Height, skeleton.Image.Height);
        for (var y = 0; y < source.Height; y++)
        for (var x = 0; x < source.Width; x++)
            Assert.False(skeleton.Image.GetPixel(x, y) && !source.GetPixel(x, y));
        Assert.Throws<ArgumentOutOfRangeException>(() => new BinaryImage(65536, 0).ToSkeleton());
    }

    [Fact]
    public void EmptyDimensionSkeletonBehaviorMatchesPinnedRustBuildProfiles()
    {
        var actual = new List<string>();
        foreach (var (width, height) in new[]
        {
            (0, 0), (0, 3), (3, 0),
            (ushort.MaxValue, 0), (ushort.MaxValue + 1, 0),
            (0, ushort.MaxValue), (0, ushort.MaxValue + 1),
        })
        {
            try
            {
                var skeleton = new BinaryImage(width, height).ToSkeleton();
                actual.Add($"{width}x{height}|returned|{skeleton.Image.Width}x{skeleton.Image.Height}|stat={skeleton.Stat.Count}");
            }
            catch (Exception exception) when (exception is OverflowException or ArgumentOutOfRangeException)
            {
                actual.Add($"{width}x{height}|panic");
            }
        }
        var actualText = string.Join('\n', actual) + "\n";
#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Skeleton", $"empty-dimensions-{profile}.snap");
        var expected = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(expected, actualText);
    }
}
