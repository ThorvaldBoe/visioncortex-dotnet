using Xunit;

namespace VisionCortex.Tests;

public sealed class SamplerAndStatisticsTests
{
    [Fact]
    public void SamplersExposeNativeSizedDimensionsAndSampleCoordinates()
    {
        static string Capture(Func<nuint> call)
        {
            try { return call().ToString(System.Globalization.CultureInfo.InvariantCulture); }
            catch (IndexOutOfRangeException) { return "panic"; }
        }
        var binaryImage = BinaryImage.FromString("*-*\n-**");
        var binary = new BinaryImageSampler(binaryImage);
        ISampler binaryInterface = binary;
        Assert.Equal((nuint)binary.Size, binary.SizeUSize);
        Assert.Equal((nuint)binary.Sample(0, 0, binary.Size, binary.Size), binary.Sample((nuint)0, (nuint)0, binary.SizeUSize, binary.SizeUSize));
        Assert.Equal((nuint)binary.Sample(0, 0, binary.Size, binary.Size), binaryInterface.Sample((nuint)0, (nuint)0, binary.SizeUSize, binary.SizeUSize));
        Assert.Equal((nuint)0, binary.Sample(nuint.MaxValue, nuint.MaxValue, nuint.MaxValue, nuint.MaxValue));
        Assert.Throws<IndexOutOfRangeException>(() => binary.Sample(nuint.MaxValue - 1, 0, nuint.MaxValue, 1));

        var colors = new ColorImage(2, 2);
        colors.SetPixel(0, 0, new(0, 0, 0));
        colors.SetPixel(1, 0, new(127, 127, 127));
        colors.SetPixel(0, 1, new(255, 255, 255));
        colors.SetPixel(1, 1, new(64, 64, 64));
        var grayscale = new GrayscaleSampler(colors, (nuint)2);
        ISampler grayscaleInterface = grayscale;
        Assert.Equal((nuint)2, grayscale.Sample((nuint)0, (nuint)0, (nuint)2, (nuint)2));
        Assert.Equal((nuint)grayscale.Size, grayscale.SizeUSize);
        Assert.Equal((nuint)grayscale.Sample(0, 0, 2, 2), grayscaleInterface.Sample((nuint)0, (nuint)0, (nuint)2, (nuint)2));
        var profile = $"binary=size={binary.SizeUSize};full={binary.Sample((nuint)0,(nuint)0,binary.SizeUSize,binary.SizeUSize)};empty={binary.Sample(nuint.MaxValue,nuint.MaxValue,nuint.MaxValue,nuint.MaxValue)};invalid={Capture(() => binary.Sample(nuint.MaxValue-1,0,nuint.MaxValue,1))}\n" +
            $"gray=size={grayscale.SizeUSize};full={grayscale.Sample((nuint)0,(nuint)0,(nuint)2,(nuint)2)};empty={grayscale.Sample(nuint.MaxValue,nuint.MaxValue,nuint.MaxValue,nuint.MaxValue)};invalid={Capture(() => grayscale.Sample(nuint.MaxValue-1,0,nuint.MaxValue,1))}\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Samplers", "usize.snap")).Replace("\r\n", "\n");
        Assert.Equal(profile + profile, fixture);
    }

    [Fact]
    public void Binary_sampler_matches_upstream_crop_resize_and_region_examples()
    {
        var source=BinaryImage.FromString("*---\n-*-\n--*-\n----\n");
        var sampler=new BinaryImageSampler(source,2,new(1,1,3,3));
        Assert.Equal(2,sampler.Size);
        Assert.Equal("* -".Replace(" ","")+"\n-*\n",sampler.Image.ToString());
        Assert.Equal(1,sampler.Sample(0,0,1,1));
        Assert.Equal(1,sampler.Sample(1,1,2,2));

        var tiny=BinaryImage.FromString("*-\n-*\n");
        Assert.Equal("**--\n--**\n",BinaryImageSampler.ResampleImage(tiny,(nuint)4,(nuint)2).ToString());
        Assert.Equal("**-\n--*\n",BinaryImageSampler.ResampleImage(tiny,3,2).ToString());
    }

    [Fact]
    public void Binary_sampler_square_resize_centers_aspect_ratio_and_counts_occupancy()
    {
        var image=BinaryImage.FromString("----\n-*--\n----\n----\n");
        var sampler=new BinaryImageSampler(image,8);
        Assert.Equal(4,sampler.Sample(0,0,8,8));
        Assert.Equal(4,sampler.Sample(2,2,4,4));
        Assert.Equal(0,sampler.Sample(4,4,8,8));
    }

    [Fact]
    public void Binary_sampler_matches_cropped_destinations_and_non_exact_resize_fixtures()
    {
        var source = BinaryImage.FromString("--\n*-\n-*");
        var destination = new BinaryImage(4, 4);
        BinaryImageSampler.ResampleImageWithCropToImage(
            source, new(0, 1, 2, 3), destination, new(0, 1, 4, 3));
        Assert.Equal("----\n**--\n--**\n----\n", destination.ToString());

        var cropped = new BinaryImage(8, 8);
        cropped.SetPixel(2, 2, true);
        var cropSampler = new BinaryImageSampler(cropped, 8, new(1, 1, 5, 5));
        Assert.Equal(4, cropSampler.Sample(0, 0, 8, 8));
        Assert.Equal(4, cropSampler.Sample(2, 2, 4, 4));

        var nonExact = new BinaryImage(6, 6);
        nonExact.SetPixel(1, 1, true);
        Assert.Equal(1, new BinaryImageSampler(nonExact, 8).Sample(0, 0, 8, 8));

        var block = new BinaryImage(3, 3);
        block.SetPixel(1, 1, true); block.SetPixel(2, 1, true);
        block.SetPixel(1, 2, true); block.SetPixel(2, 2, true);
        Assert.Equal("--\n-*\n", BinaryImageSampler.ResampleImage(block, 2, 2).ToString());
    }

    [Fact]
    public void Grayscale_sampler_uses_red_channel_and_integer_darkness_occupancy()
    {
        var image=ColorImage.FromRgbaBytes(2,2,[0,0,0,255,128,0,0,255,255,0,0,255,64,0,0,255]);
        var sampler=new GrayscaleSampler(image,2);
        Assert.Equal(2,sampler.Sample(0,0,2,2));
        Assert.Equal(1,sampler.Sample(0,0,1,1));
        Assert.Equal(0,sampler.Sample(1,0,2,1));
    }

    [Fact]
    public void Binary_and_grayscale_sampler_outputs_match_pinned_rust_regions_and_masks()
    {
        static string Regions(int size, Func<int, int, int, int, int> sample)
        {
            var values = new List<int> { sample(0, 0, size, size) };
            var half = size / 2;
            values.Add(sample(0, 0, half, half));
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++) values.Add(sample(x, y, x + 1, y + 1));
            return string.Join(',', values);
        }

        static string Binary(string name, string source, int size, BoundingRect? crop)
        {
            var input = BinaryImage.FromString(source);
            var sampler = crop is null
                ? new BinaryImageSampler(input, size)
                : new BinaryImageSampler(input, size, crop.Value);
            var rect = sampler.BoundingRect;
            var mask = sampler.Image.ToString().Replace("\r", "").Replace("\n", "/").TrimEnd('/');
            return $"{name}|{sampler.Size}|{rect.Left},{rect.Top},{rect.Right},{rect.Bottom}|{mask}|{Regions(sampler.Size, sampler.Sample)}";
        }

        static string Gray(string name, byte[] values, int width, int height, int size)
        {
            var image = new ColorImage(width, height);
            for (var i = 0; i < values.Length; i++) image.SetPixel(i % width, i / width, new Color(values[i], (byte)0, (byte)0));
            var sampler = new GrayscaleSampler(image, size);
            return $"{name}|{sampler.Size}|{string.Join(',', values)}|{Regions(size, sampler.Sample)}";
        }

        static string Overlay(string name, string sourceText, string destinationText, BoundingRect sourceRect, BoundingRect destinationRect, bool overlay)
        {
            var source = BinaryImage.FromString(sourceText);
            var destination = BinaryImage.FromString(destinationText);
            BinaryImageSampler.ResampleImageWithCropToImageOverlay(source, sourceRect, destination, destinationRect, overlay);
            var mask = destination.ToString().Replace("\r", "").Replace("\n", "/").TrimEnd('/');
            return $"{name}|{destination.Width}x{destination.Height}|{mask}";
        }

        static string BinaryPattern(int width, int height) => string.Join('\n', Enumerable.Range(0, height)
            .Select(y => new string(Enumerable.Range(0, width).Select(x => (x * 7 + y * 11) % 13 < 5 ? '*' : '-').ToArray())));
        static byte[] GrayscalePattern(int count) => Enumerable.Range(0, count)
            .Select(i => (byte)((i * 73 + i / 7 * 19) % 256)).ToArray();

        static uint Next(ref uint state) => state = unchecked(state * 1_664_525 + 1_013_904_223);

        var outputs = new List<string>
        {
            Binary("binary-upscale", "*-\n-*", 4, null),
            Binary("binary-nonsquare", "*-*\n--*", 5, null),
            Binary("binary-crop", "*---*\n-**--\n--*-*", 5, new BoundingRect(1, 0, 4, 3)),
            Binary("binary-wide", "*-**-*", 7, null),
            Binary("binary-tall-narrow", "*\n-\n*\n-\n*", 7, null),
            Gray("gray-nonsquare", [0,64,128,192,255,17], 3, 2, 5),
            Gray("gray-tall", [255,128,0,64,192,32,220,11], 2, 4, 3),
            Gray("gray-wide", [0,40,80,120,160,200,240], 7, 1, 5),
            Gray("gray-tall-narrow", [255,210,170,130,90,50,10], 1, 7, 5),
            Binary("binary-extreme-wide", BinaryPattern(257, 3), 31, null),
            Binary("binary-extreme-tall", BinaryPattern(3, 257), 31, null),
            Gray("gray-extreme-wide", GrayscalePattern(257 * 3), 257, 3, 31),
            Gray("gray-extreme-tall", GrayscalePattern(257 * 3), 3, 257, 31),
            Binary("binary-large-wide", BinaryPattern(513, 257), 47, null),
            Binary("binary-large-tall", BinaryPattern(257, 513), 47, null),
            Binary("binary-large-wide-crop", BinaryPattern(513, 257), 47, new BoundingRect(17, 3, 254, 240)),
            Gray("gray-large-wide", GrayscalePattern(513 * 257), 513, 257, 47),
            Gray("gray-large-tall", GrayscalePattern(513 * 257), 257, 513, 47),
            Binary("binary-extra-wide", BinaryPattern(1025, 17), 47, null),
            Binary("binary-extra-tall", BinaryPattern(17, 1025), 47, null),
            Binary("binary-extra-wide-square-crop", BinaryPattern(1025, 17), 47, new BoundingRect(504, 0, 521, 17)),
            Gray("gray-extra-wide", GrayscalePattern(1025 * 17), 1025, 17, 47),
            Gray("gray-extra-tall", GrayscalePattern(1025 * 17), 17, 1025, 47),
        };

        uint binaryState = 0x71c3_9a5d;
        for (var testCase = 0; testCase < 24; testCase++)
        {
            var width = 1 + (int)(Next(ref binaryState) % 17);
            var height = 1 + (int)(Next(ref binaryState) % 17);
            var size = 1 + (int)(Next(ref binaryState) % 11);
            var rows = new string[height];
            for (var y = 0; y < height; y++)
            {
                var row = new char[width];
                for (var x = 0; x < width; x++) row[x] = Next(ref binaryState) % 5 < 2 ? '*' : '-';
                rows[y] = new string(row);
            }
            BoundingRect? crop = null;
            if (testCase % 3 == 0)
            {
                var side = 1 + (int)(Next(ref binaryState) % (uint)Math.Min(width, height));
                var left = (int)(Next(ref binaryState) % (uint)(width - side + 1));
                var top = (int)(Next(ref binaryState) % (uint)(height - side + 1));
                crop = new BoundingRect(left, top, left + side, top + side);
            }
            outputs.Add(Binary($"binary-seeded-{testCase:00}", string.Join('\n', rows), size, crop));
        }

        uint grayState = 0x2f86_b1e7;
        for (var testCase = 0; testCase < 24; testCase++)
        {
            var width = 1 + (int)(Next(ref grayState) % 17);
            var height = 1 + (int)(Next(ref grayState) % 17);
            var size = 1 + (int)(Next(ref grayState) % 11);
            var values = Enumerable.Range(0, width * height).Select(_ => (byte)Next(ref grayState)).ToArray();
            outputs.Add(Gray($"gray-seeded-{testCase:00}", values, width, height, size));
        }

        for (var testCase = 0; testCase < 12; testCase++)
        {
            var width = 4 + testCase % 4;
            var height = 3 + testCase % 3;
            var sourceRows = Enumerable.Range(0, height).Select(y => new string(Enumerable.Range(0, width)
                .Select(x => (x * 5 + y * 7 + testCase) % 4 < 2 ? '*' : '-').ToArray()));
            var destinationRows = Enumerable.Range(0, 7).Select(y => new string(Enumerable.Range(0, 8)
                .Select(x => (x * 3 + y * 5 + testCase) % 7 < 3 ? '*' : '-').ToArray()));
            var sourceRect = new BoundingRect(1, 0, width, height);
            var targetWidth = 3 + testCase % 4;
            var targetHeight = 2 + testCase % 3;
            var left = 1 + testCase % 2;
            var destinationRect = new BoundingRect(left, 1, left + targetWidth, 1 + targetHeight);
            outputs.Add(Overlay($"overlay-{testCase:00}", string.Join('\n', sourceRows), string.Join('\n', destinationRows),
                sourceRect, destinationRect, testCase % 2 == 0));
        }

        var wideToTallSource = BinaryPattern(1025, 17);
        var wideToTallDestination = BinaryPattern(263, 517);
        var wideRect = new BoundingRect(0, 0, 1025, 17);
        var tallTargetRect = new BoundingRect(3, 2, 260, 515);
        outputs.Add(Overlay("overlay-extra-wide-to-tall", wideToTallSource, wideToTallDestination, wideRect, tallTargetRect, true));
        outputs.Add(Overlay("overlay-extra-wide-to-tall-no-overlay", wideToTallSource, wideToTallDestination, wideRect, tallTargetRect, false));

        var tallToWideSource = BinaryPattern(17, 1025);
        var tallToWideDestination = BinaryPattern(517, 263);
        var tallRect = new BoundingRect(0, 0, 17, 1025);
        var wideTargetRect = new BoundingRect(2, 3, 515, 260);
        outputs.Add(Overlay("overlay-extra-tall-to-wide", tallToWideSource, tallToWideDestination, tallRect, wideTargetRect, true));
        outputs.Add(Overlay("overlay-extra-tall-to-wide-no-overlay", tallToWideSource, tallToWideDestination, tallRect, wideTargetRect, false));

        var millionPixelSource = BinaryPattern(1025, 1025);
        var millionPixelDestination = BinaryPattern(1025, 1025);
        var fullDestinationRect = new BoundingRect(0, 0, 1025, 1025);
        outputs.Add(Overlay("overlay-million-pixel-destination", millionPixelSource, millionPixelDestination, fullDestinationRect, fullDestinationRect, true));
        outputs.Add(Overlay("overlay-million-pixel-destination-no-overlay", millionPixelSource, millionPixelDestination, fullDestinationRect, fullDestinationRect, false));

        var smallSource = BinaryPattern(17, 17);
        var fourMillionPixelDestination = BinaryPattern(2048, 2048);
        var fullLargeRect = new BoundingRect(0, 0, 2048, 2048);
        outputs.Add(Overlay("overlay-four-million-pixel-destination", smallSource, fourMillionPixelDestination, new BoundingRect(0, 0, 17, 17), fullLargeRect, true));
        outputs.Add(Overlay("overlay-four-million-pixel-destination-no-overlay", smallSource, fourMillionPixelDestination, new BoundingRect(0, 0, 17, 17), fullLargeRect, false));

        var aboveFourMillionPixelDestination = BinaryPattern(2049, 2049);
        var fullAboveFourMillionRect = new BoundingRect(0, 0, 2049, 2049);
        outputs.Add(Overlay("overlay-above-four-million-pixel-destination", smallSource, aboveFourMillionPixelDestination,
            new BoundingRect(0, 0, 17, 17), fullAboveFourMillionRect, true));
        outputs.Add(Overlay("overlay-above-four-million-pixel-destination-no-overlay", smallSource, aboveFourMillionPixelDestination,
            new BoundingRect(0, 0, 17, 17), fullAboveFourMillionRect, false));

        var actual = string.Join('\n', outputs) + "\n";

        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Samplers", "full-output.snap"));
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Samplers_preserve_zero_dimensions_and_fail_on_out_of_range_regions_like_rust()
    {
        var emptyBinary = new BinaryImage(0, 2);
        var emptySquare = new BinaryImageSampler(emptyBinary, 0);
        Assert.Equal(0, emptySquare.Size);
        Assert.Equal(string.Empty, emptySquare.Image.ToString());
        var expanded = new BinaryImageSampler(emptyBinary, 2);
        Assert.Equal(2, expanded.Size);
        Assert.Equal("--\n--\n", expanded.Image.ToString());

        var emptyColor = new ColorImage(0, 2);
        var grayscale = new GrayscaleSampler(emptyColor, 2);
        Assert.Equal(2, grayscale.Size);
        Assert.Equal(0, grayscale.Sample(0, 0, 2, 2));

        var binary = new BinaryImageSampler(BinaryImage.FromString("*"), 1);
        Assert.Throws<IndexOutOfRangeException>(() => binary.Sample(0, 0, 2, 2));
        var grayImage = new ColorImage(1, 1);
        grayImage.SetPixel(0, 0, new Color(0, 0, 0));
        var gray = new GrayscaleSampler(grayImage, 1);
        Assert.Throws<IndexOutOfRangeException>(() => gray.Sample(0, 0, 2, 2));
        var grayLargeIndex = new GrayscaleSampler(new ColorImage(2, 2), 2);
        Assert.Throws<IndexOutOfRangeException>(() => grayLargeIndex.Sample(0, 1_500_000_000, 1, 1_500_000_001));
    }

    [Fact]
    public void Sampler_empty_and_oversized_regions_preserve_iteration_short_circuits()
    {
        var binary = new BinaryImageSampler(BinaryImage.FromString("*-\n**"), 2);
        var grayImage = new ColorImage(2, 2);
        for (var y = 0; y < 2; y++)
        for (var x = 0; x < 2; x++) grayImage.SetPixel(x, y, new Color(255, 255, 255));
        var gray = new GrayscaleSampler(grayImage, 2);
        var flatIndexed = new BinaryImage(2, 2);
        flatIndexed.SetPixel(2, 0, true);
        Assert.True(flatIndexed.GetPixel(0, 1));
        Assert.True(flatIndexed.GetPixel(2, 0));
        Assert.False(flatIndexed.GetPixelSafe(2, 0));

        var resampleDestination = new BinaryImage(2, 2);
        BinaryImageSampler.ResampleImageWithCropToImage(
            BinaryImage.FromString("*"), default, resampleDestination, new BoundingRect(2, 0, 3, 1));
        Assert.True(resampleDestination.GetPixel(0, 1));

        Assert.Equal(0, binary.Sample(1, 0, 0, 1));
        Assert.Equal(0, binary.Sample(0, 2, 0, 3));
        Assert.Equal(0, binary.Sample(0, 1, 2, 0));
        Assert.Equal(0, gray.Sample(1, 0, 0, 1));
        Assert.Equal(0, gray.Sample(0, 2, 0, 3));
        Assert.Equal(0, gray.Sample(0, 1, 2, 0));

        Assert.Equal(1, binary.Sample(2, 0, 3, 1));
        Assert.Equal(0, gray.Sample(2, 0, 3, 1));
        Assert.Throws<IndexOutOfRangeException>(() => binary.Sample(0, 2, 1, 3));
        Assert.Throws<IndexOutOfRangeException>(() => gray.Sample(0, 2, 1, 3));
    }

    [Fact]
    public void Statistics_build_mean_mode_median_and_sample_deviation()
    {
        var simple=new SimpleStatBuilder();simple.Add(1);simple.Add(2);simple.Add(3);
        Assert.Equal(new SimpleStat(3,2,1),simple.Build());
        var sample=new SampleStatBuilder();foreach(var x in new[]{1,2,2,3})sample.Add(x);
        Assert.Equal(new SampleStat(4,2,2,2,3,2,Math.Sqrt(2.0/3)),sample.Build());
        Assert.Equal(2,sample.Percentile(50));
        Assert.Equal(2,SampleStatBuilder.MedianFrequency([1,2],new Dictionary<int,int>{{1,3},{2,1}}));
    }

    [Fact]
    public void Percentile_uses_current_sequence_order_and_matches_pinned_failure_edges()
    {
        var sample = new SampleStatBuilder();
        sample.Add(9); sample.Add(1); sample.Add(5);
        Assert.Equal(9, sample.Percentile(0));
        Assert.Equal(1, sample.Percentile(50));
        sample.Build();
        Assert.Equal(1, sample.Percentile(0));
        Assert.Equal(5, sample.Percentile(50));
        Assert.Equal(9, sample.Percentile(99));
        Assert.Throws<ArgumentOutOfRangeException>(() => sample.Percentile(100));
        Assert.Throws<ArgumentOutOfRangeException>(() => sample.Percentile(uint.MaxValue));
        Assert.Equal(0, new SampleStatBuilder().Percentile(uint.MaxValue));
    }

    [Fact]
    public void Empty_stats_and_color_channel_stats_match_upstream_defaults()
    {
        Assert.Equal(new SimpleStat(0,0,0),new SimpleStatBuilder().Build());
        var empty=new SampleStatBuilder().Build();
        Assert.Equal(new SampleStat(0,0,0,0,0,0,0),empty);
        var colors=new ColorStatBuilder();colors.Add(new(10,20,30));colors.Add(new(20,40,50));
        var result=colors.Build();
        Assert.Equal(new ColorI32(15,30,40),result.Mean);
        Assert.Equal(7.0710678118654755,result.Deviation.R,12);
    }

    [Fact]
    public void StatisticIntegerArithmeticMatchesRustBuildProfileOnOverflow()
    {
        var sum = new SimpleStatBuilder();
        for (var i = 0; i < 46_341; i++) sum.Add(46_340);
        var square = new SimpleStatBuilder();
#if DEBUG
        Assert.Throws<OverflowException>(() => sum.Add(46_340));
        Assert.Throws<OverflowException>(() => square.Add(46_341));
        Assert.Throws<OverflowException>(() => SampleStatBuilder.Median([int.MaxValue, int.MaxValue]));
        Assert.Throws<OverflowException>(() => SampleStatBuilder.MedianFrequency(
            [1, 2], new Dictionary<int, int> { [1] = int.MaxValue, [2] = 1 }));
#else
        sum.Add(46_340);
        square.Add(46_341);
        Assert.Equal(-1, SampleStatBuilder.Median([int.MaxValue, int.MaxValue]));
        Assert.Equal(-1_073_741_824, SampleStatBuilder.MedianFrequency(
            [1, 2], new Dictionary<int, int> { [1] = int.MaxValue, [2] = 1 }));
#endif
    }
}
