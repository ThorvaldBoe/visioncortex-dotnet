using VisionCortex;
using Xunit;

namespace VisionCortex.Tests;

public sealed class ImageFormatTests
{
    [Fact]
    public void NativeSizedImageDimensionsAndPixelAccessMatchPinnedRust()
    {
        static string Capture(Action call)
        {
            try { call(); return "returned"; }
            catch (Exception) { return "panic"; }
        }
        static string CaptureValue(Func<string> call)
        {
            try { return call(); }
            catch (Exception) { return "panic"; }
        }
        var binary = new BinaryImage((nuint)2,(nuint)2);
        Assert.Equal((nuint)2,BinaryImage.NewWH((nuint)2,(nuint)2).WidthUSize);
        Assert.Equal(BinaryImage.NewWH(4,4).ToString(),BinaryImage.NewWH((nuint)4,(nuint)4).ToString());
        Assert.Equal(BinaryImage.FromString("-*\n**").Uncrop(4,4).ToString(),BinaryImage.FromString("-*\n**").Uncrop((nuint)4,(nuint)4).ToString());
        binary.SetPixel((nuint)1,(nuint)1,true);
        binary.SetPixelIndex((nuint)1,true);
        var color = new ColorImage((nuint)2,(nuint)1);
        Assert.Equal((nuint)2,ColorImage.NewWH((nuint)2,(nuint)1).WidthUSize);
        color.SetPixel((nuint)1,(nuint)0,new Color(7,8,9,10));
        color.SetPixelAt((nuint)0,new Color(1,2,3,4));
        var emptyBinary = new BinaryImage(nuint.MaxValue,0).Clone();
        var emptyColor = new ColorImage(0,nuint.MaxValue);
        var scalar = new ScalarField<ushort>((nuint)3, (nuint)2);
        scalar.SetPixel((nuint)1, (nuint)1, 514);
        scalar.SetPixel((nuint)3, (nuint)0, 73);
        scalar.SetPixel(nuint.MaxValue, (nuint)0, 99);
        var emptyScalar = new ScalarField<byte>(nuint.MaxValue, 0);
        var emptyMono = new MonoImage(nuint.MaxValue, 0);
        Assert.Equal(nuint.MaxValue, emptyScalar.WidthUSize);
        Assert.Equal((nuint)0, emptyScalar.HeightUSize);
        Assert.Equal(nuint.MaxValue, emptyMono.WidthUSize);
        Assert.Equal((nuint)0, emptyMono.HeightUSize);
        var emptyScalarAccess = Capture(() => emptyScalar.GetPixel((nuint)0, (nuint)0));
        var emptyMonoAccess = Capture(() => emptyMono.GetPixel((nuint)0, (nuint)0));
        var overflowingScalar = new ScalarField<byte>((nuint)1, (nuint)1);
        overflowingScalar.SetPixel((nuint)0, (nuint)0, 5);
        var scalarOverflowGet = CaptureValue(() => overflowingScalar.GetPixel(nuint.MaxValue, (nuint)1).ToString());
        var scalarOverflowSet = Capture(() => overflowingScalar.SetPixel(nuint.MaxValue, (nuint)1, 9));
        Assert.False(emptyBinary.GetPixelSafe(0,0));
        Assert.Null(emptyColor.GetPixelSafe(0,0));
        var actual = $"binary={binary.WidthUSize}x{binary.HeightUSize};pixels={Bool(binary.GetPixel((nuint)1,(nuint)1))},{Bool(binary.GetPixel((nuint)1,(nuint)0))},{Bool(binary.GetPixel((nuint)0,(nuint)0))};invalid={Capture(()=>binary.GetPixel(nuint.MaxValue,0))};invalid_set={Capture(()=>binary.SetPixelIndex(nuint.MaxValue,true))}\n" +
            $"color={color.WidthUSize}x{color.HeightUSize};pixels={Format(color.GetPixel((nuint)1,(nuint)0))},{Format(color.GetPixelAt((nuint)0))};invalid={Capture(()=>color.GetPixelAt(nuint.MaxValue))}\n" +
            $"empty-binary={emptyBinary.WidthUSize}x{emptyBinary.HeightUSize};empty-color={emptyColor.WidthUSize}x{emptyColor.HeightUSize}\n" +
            $"scalar=alias:{scalar.GetPixel((nuint)3,(nuint)0)};row:{scalar.GetPixel((nuint)0,(nuint)1)};stored:{scalar.GetPixel((nuint)1,(nuint)1)};default:{scalar.GetPixel((nuint)0,(nuint)0)}\n" +
            $"scalar-empty-access={emptyScalarAccess}\n" +
            $"mono-empty-access={emptyMonoAccess}\n" +
            $"scalar-overflow=get:{scalarOverflowGet};set:{scalarOverflowSet};value={overflowingScalar.GetPixel((nuint)0,(nuint)0)}\n";
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Images","usize.snap")).Replace("\r\n","\n");
        var fixtureLines = fixture.Split('\n', StringSplitOptions.RemoveEmptyEntries);
#if DEBUG
        var expected = string.Join('\n', fixtureLines.Take(7)) + "\n";
#else
        var expected = string.Join('\n', fixtureLines.Skip(7).Take(7)) + "\n";
#endif
        Assert.Equal(expected,actual);
        Assert.Equal(Shape.Circle(7,5).Image.ToString(),Shape.Circle((nuint)7,(nuint)5).Image.ToString());
        Assert.Equal(Shape.Ellipse(7,5).Image.ToString(),Shape.Ellipse((nuint)7,(nuint)5).Image.ToString());
        static string Format(Color value) => $"{value.R},{value.G},{value.B},{value.A}";
        static string Bool(bool value) => value ? "true" : "false";
    }

    [Fact]
    public void Seeded_color_binary_and_rgba_conversion_outputs_match_pinned_rust()
    {
        static string Hex(IEnumerable<byte> bytes) => Convert.ToHexString(bytes.ToArray()).ToLowerInvariant();
        static string Packed(BinaryImage image)
        {
            var bytes = new byte[(image.Pixels.Count + 7) / 8];
            for (var i = 0; i < image.Pixels.Count; i++)
                if (image.Pixels[i]) bytes[i >> 3] |= (byte)(1 << (7 - (i & 7)));
            return Hex(bytes);
        }
        static string Mask(BinaryImage image) => image.ToString().Replace("\r", "").Replace('\n', '/').TrimEnd('/');

        var lines = new List<string>
        {
            "color-to-binary rows=---/**- packed=[18] visited=1,2,3,4;10,20,30,40;11,0,0,255;12,1,2,0;200,150,100,7;0,0,0,255",
            "binary-to-color rgba=0,0,0,255;255,255,255,255;0,0,0,255;255,255,255,255;0,0,0,255;0,0,0,255",
        };
        var nativeEmptyRoundTrip = new BinaryImage(nuint.MaxValue, 0).ToColorImage();
        lines.Add($"native-empty-binary-to-color={nativeEmptyRoundTrip.WidthUSize}x{nativeEmptyRoundTrip.HeightUSize};rgba={Hex(nativeEmptyRoundTrip.Pixels)}");
        var nativeEmptyRotation = new BinaryImage(nuint.MaxValue, 0).Rotate(0.0);
        lines.Add($"native-empty-binary-rotate={nativeEmptyRotation.WidthUSize}x{nativeEmptyRotation.HeightUSize};pixels={(nativeEmptyRotation.Pixels.Count + 7) / 8}");
        var nativeVisits = 0;
        var nativeEmptyBinary = new ColorImage(nuint.MaxValue, 0).ToBinaryImage(_ => { nativeVisits++; return false; });
        lines.Add($"native-empty-color-to-binary={nativeEmptyBinary.WidthUSize}x{nativeEmptyBinary.HeightUSize};packed-bytes={(nativeEmptyBinary.Pixels.Count + 7) / 8};visits={nativeVisits}");
        for (var testCase = 0; testCase < 64; testCase++)
        {
            var width = testCase % 17;
            var height = testCase * 5 % 13;
            var image = new ColorImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                image.SetPixel(x, y, new Color(
                    (byte)((x * 17 + y * 7 + testCase * 3) % 256),
                    (byte)((x * 11 + y * 19 + testCase * 5) % 256),
                    (byte)((x * 23 + y * 3 + testCase * 13) % 256),
                    (byte)((x * 29 + y * 31 + testCase * 9) % 256)));
            var visits = 0;
            var binary = image.ToBinaryImage(color => (color.R + color.A + visits++) % 3 == 0);
            var roundTrip = binary.ToColorImage();
            lines.Add($"seeded|{testCase}|{width}x{height}|rgba={Hex(image.Pixels)}|mask-bytes={Packed(binary)}|mask={Mask(binary)}|round-trip={Hex(roundTrip.Pixels)}");
        }

        var fixture = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", "format-seeded.snap"));
        Assert.Equal(fixture, lines);
    }

    [Fact]
    public void Color_image_iterator_matches_pinned_row_major_and_exhaustion_results()
    {
        static string Show(Color? color) => color is { } value ? $"{value.R},{value.G},{value.B},{value.A}" : "none";
        var image = new ColorImage(3,2);
        var colors = new[]
        {
            new Color(1,2,3,4), new Color(10,20,30,40), new Color(11,0,0,255),
            new Color(12,1,2,0), new Color(200,150,100,7), new Color(0,0,0,255),
        };
        for (var i=0;i<colors.Length;i++) image.SetPixelAt(i,colors[i]);
        var iterator=image.Iter();
        var values=Enumerable.Range(0,8).Select(_=>Show(iterator.Next()));
        var lines = new List<string> { $"image-3x2={string.Join(';',values)}" };
        foreach (var (width,height) in new (nuint Width, nuint Height)[]
        {
            (0,0), (0,2), (2,0), (nuint.MaxValue,0), (0,nuint.MaxValue), ((nuint)1 << 32,0)
        })
        {
            var empty=new ColorImage(width,height).Iter();
            lines.Add($"empty-{width}x{height}={Show(empty.Next())};{Show(empty.Next())}");
        }
        var actual=string.Join('\n',lines)+"\n";
        var fixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"Fixtures","Images","color-image-iterator.snap")).Replace("\r\n","\n");
        Assert.Equal(fixture,actual);
        Assert.Equal(colors, image.PixelsAsColors());
    }

    [Fact]
    public void RotateAtZeroPreservesCompleteMaskAndPasteUsesSignedOffset()
    {
        var source = BinaryImage.FromString("*--\n-**\n");
        Assert.Equal(source.ToString(), source.Rotate(0).ToString());
        var canvas = new BinaryImage(5, 4);
        canvas.PasteFrom(source, new(2, 1));
        Assert.Equal("-----\n--*--\n---**\n-----\n", canvas.ToString());
        Assert.Throws<IndexOutOfRangeException>(() => canvas.PasteFrom(source, new(-1, 0)));
    }

    [Fact]
    public void Binary_uncrop_underflow_matches_pinned_debug_and_release_outputs()
    {
        var empty = new BinaryImage(2, 1);
        var set = BinaryImage.FromString("-*");
        var actual = $"empty={Capture(empty)}\nset={Capture(set)}\n";
#if DEBUG
        const string fixtureName = "uncrop-underflow-debug.snap";
#else
        const string fixtureName = "uncrop-underflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);

        static string Capture(BinaryImage image)
        {
            try { return image.Uncrop(1, 1).ToString().Replace('\n', '/').TrimEnd('/'); }
            catch (Exception) { return "panic"; }
        }
    }

    [Fact]
    public void Binary_paste_negative_offset_matches_pinned_debug_and_release_outputs()
    {
        var actual = string.Join("\n", new[]
        {
            $"pixel-at-one={Capture(BinaryImage.FromString("-*"))}",
            $"pixel-at-zero={Capture(BinaryImage.FromString("*-"))}",
            $"empty-source={Capture(BinaryImage.FromString("--"))}",
        }) + "\n";
#if DEBUG
        const string fixtureName = "paste-overflow-debug.snap";
#else
        const string fixtureName = "paste-overflow-release.snap";
#endif
        var fixture = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", fixtureName)).Replace("\r\n", "\n");
        Assert.Equal(fixture, actual);

        static string Capture(BinaryImage source)
        {
            var destination = new BinaryImage(1, 1);
            try { destination.PasteFrom(source, new(-1, 0)); return "ok:" + destination.ToString().Replace('\n', '/').TrimEnd('/'); }
            catch (Exception) { return "panic:" + destination.ToString().Replace('\n', '/').TrimEnd('/'); }
        }
    }

    [Fact]
    public void Binary_rotation_matches_the_complete_pinned_0_9_3_golden_mask()
    {
        var input = """
-----------*************---------
---------*****************-------
-------*********************-----
-----************************----
----**************************---
---****************************--
--*****************************--
--******************************-
-*******************************-
-********************************
*********************************
*********************************
********************************-
********************************-
********************************-
*******************************--
-******************************--
-*****************************---
--***************************----
---*************************-----
----***********************------
-----*********************-------
-------*****************---------
---------************------------
""";
        var expected = """
-----------------------------
-----------------------------
-----------****-*------------
---------**********----------
-------*************---------
------***************--------
-----*****************-------
-----*******************-----
-----*******************-----
----*********************----
----*********************----
---***********************---
---************************--
--*************************--
---************************--
---************************--
---************************--
---************************--
---*************************-
---*************************-
----************************-
----************************-
----************************-
----************************-
----************************-
-----***********************-
------*********************--
------*********************--
-------*******************---
--------*****************----
---------****************----
-----------**************----
------------***********------
---------------******--------
------------------*----------
-----------------------------
-----------------------------
""";
        Assert.Equal(expected.Replace("\r\n", "\n") + "\n", BinaryImage.FromString(input).Rotate(1.3962634015954636).ToString());
    }

    [Fact]
    public void BilinearSamplerInterpolatesAllRgbaChannelsAndChecksBounds()
    {
        var image = new ColorImage(2, 2);
        image.SetPixel(0, 0, new(0, 0, 0, 0));
        image.SetPixel(1, 0, new(100, 20, 40, 80));
        image.SetPixel(0, 1, new(200, 40, 80, 160));
        image.SetPixel(1, 1, new(255, 60, 120, 240));
        Assert.Equal(new Color(138, 30, 60, 120), image.SamplePixelAt(new(0.5f, 0.5f)));
        Assert.Equal(new Color(100, 20, 40, 80), image.SamplePixelAt(new(1, 0)));
        Assert.Null(image.SamplePixelAtSafe(new(-0.01f, 0)));
        Assert.Null(image.SamplePixelAtSafe(new(1.01f, 0)));
        Assert.Throws<IndexOutOfRangeException>(() => image.SamplePixelAt(new(2, 1)));
        Assert.Equal(new Color(100, 20, 40, 80), image.SamplePixelAt(new(-0.5f, 0.5f)));
        var positiveNaN = BitConverter.Int32BitsToSingle(0x7fc00000);
        Assert.Equal(new Color(0, 0, 0, 0), image.SamplePixelAtSafe(new(positiveNaN, 0.5f)));
    }

    [Fact]
    public void SafeBilinearSamplerMatchesPinnedEmptyDimensionShortCircuitAndProfileFailures()
    {
        static string Capture(ColorImage image, PointF32 point)
        {
            try
            {
                var result = image.SamplePixelAtSafe(point);
                return result is null ? "none" : $"rgba={result.Value.R},{result.Value.G},{result.Value.B},{result.Value.A}";
            }
            catch (Exception) { return "panic"; }
        }

        var emptyWidth = new ColorImage(0, 2);
        var emptyHeight = new ColorImage(2, 0);
        var empty = new ColorImage(0, 0);
        var pixel = new ColorImage(1, 1);
        pixel.SetPixel(0, 0, new(17, 51, 204, 128));
        var nan = BitConverter.Int32BitsToSingle(unchecked((int)0x7fc00000));
        var negativeNan = BitConverter.Int32BitsToSingle(unchecked((int)0xffc00000));
        var infinity = float.PositiveInfinity;
        var actual = string.Join('\n', new[]
        {
            $"empty-width-negative={Capture(emptyWidth, new(-1, 0))}",
            $"empty-width-negative-zero={Capture(emptyWidth, new(-0.0f, 0))}",
            $"empty-width-origin={Capture(emptyWidth, new(0, 0))}",
            $"empty-height-negative={Capture(emptyHeight, new(0, -1))}",
            $"empty-height-origin={Capture(emptyHeight, new(0, 0))}",
            $"empty-height-x-outside={Capture(emptyHeight, new(10, 0))}",
            $"empty-origin={Capture(empty, new(0, 0))}",
            $"empty-nan={Capture(empty, new(nan, 0))}",
            $"empty-negative-nan={Capture(empty, new(negativeNan, 0))}",
            $"pixel-nan={Capture(pixel, new(nan, 0))}",
            $"pixel-negative-nan={Capture(pixel, new(negativeNan, 0))}",
            $"pixel-positive-infinity={Capture(pixel, new(infinity, 0))}",
            $"pixel-negative-infinity={Capture(pixel, new(float.NegativeInfinity, 0))}"
        }) + "\n";
#if DEBUG
        const string fixtureName = "sample-safe-edges-debug.snap";
#else
        const string fixtureName = "sample-safe-edges-release.snap";
#endif
        var fixtureLines = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", fixtureName));
        var fixture = string.Join('\n', fixtureLines.Take(13)) + "\n";
        Assert.Equal(fixture, actual);
    }

    [Fact]
    public void Seeded_bilinear_samples_match_pinned_full_rgba_and_sample_outputs()
    {
        static string Hex(IEnumerable<byte> bytes) => Convert.ToHexString(bytes.ToArray()).ToLowerInvariant();
        var lines = new List<string>();
        for (var testCase = 0; testCase < 64; testCase++)
        {
            var width = 1 + testCase % 9;
            var height = 1 + testCase * 5 % 8;
            var image = new ColorImage(width, height);
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                image.SetPixel(x, y, new Color(
                    (byte)((x * 13 + y * 17 + testCase * 3) % 256),
                    (byte)((x * 7 + y * 23 + testCase * 5) % 256),
                    (byte)((x * 19 + y * 11 + testCase * 9) % 256),
                    (byte)((x * 29 + y * 3 + testCase * 15) % 256)));
            var samples = new List<string>();
            for (var i = 0; i < 8; i++)
            {
                var x = (testCase * 7 + i * 3) % width;
                var y = (testCase * 5 + i * 2) % height;
                var fx = x + 1 == width ? 0f : (testCase + i) % 4 * 0.25f;
                var fy = y + 1 == height ? 0f : (testCase * 3 + i) % 4 * 0.25f;
                var point = new PointF32(x + fx, y + fy);
                var direct = image.SamplePixelAt(point);
                var safe = image.SamplePixelAtSafe(point)!.Value;
                samples.Add($"{BitConverter.SingleToUInt32Bits(point.X):x8},{BitConverter.SingleToUInt32Bits(point.Y):x8}:{direct.R},{direct.G},{direct.B},{direct.A}:{safe.R},{safe.G},{safe.B},{safe.A}");
            }
            lines.Add($"sampled|{testCase}|{width}x{height}|rgba={Hex(image.Pixels)}|samples={string.Join(';', samples)}");
        }

#if DEBUG
        const string profile = "debug";
#else
        const string profile = "release";
#endif
        var fixture = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Images", $"sample-safe-edges-{profile}.snap"));
        Assert.Equal(fixture.Skip(13), lines);
    }

    [Fact]
    public void ScalarFieldAndMonoImageUseRowMajorCoordinates()
    {
        var mono = new MonoImage(3, 2);
        mono.SetPixel(2, 1, 514);
        Assert.Equal((ushort)514, mono.GetPixel(2, 1));
        Assert.Throws<IndexOutOfRangeException>(() => mono.GetPixel(3, 1));
        var field = new ScalarField<int>(2, 2);
        field.SetPixel(1, 0, 42);
        Assert.Equal(42, field.GetPixel(1, 0));
    }
}
