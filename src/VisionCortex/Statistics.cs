namespace VisionCortex;

public sealed record SimpleStat(int Count,double Mean,double Deviation);
public sealed record SampleStat(int Count,int Mode,int Median,int MedianFrequency,int HistogramBins,double Mean,double Deviation);

public sealed class SimpleStatBuilder
{
    private int _sum;private ulong _squareSum;private uint _count;
    public void Add(int value)
    {
        _sum = RustArithmetic.AddI32(_sum, value);
        var square = unchecked((ulong)RustArithmetic.MultiplyI32(value, value));
        _squareSum = RustArithmetic.AddU64(_squareSum, square);
        _count = RustArithmetic.AddU32(_count, 1);
    }
    public SimpleStat Build()
    {
        var mean=_count==0?0:(double)_sum/_count;
        var variance=_count>1?((double)_squareSum-_sum*mean)/(_count-1):0;
        return new(unchecked((int)_count),mean,Math.Sqrt(variance));
    }
}

public sealed class SampleStatBuilder
{
    private readonly SimpleStatBuilder _simple=new();private readonly List<int> _sequence=[];private readonly Dictionary<int,int> _histogram=[];
    public void Add(int value){_simple.Add(value);_histogram[value]=RustArithmetic.AddI32(_histogram.GetValueOrDefault(value),1);_sequence.Add(value);}
    public SampleStat Build()
    {
        var basic=_simple.Build();_sequence.Sort();
        var mode=_histogram.Count==0?0:_histogram.OrderByDescending(kv=>kv.Value).ThenBy(kv=>kv.Key).First().Key;
        var median=Median(_sequence);var frequency=MedianFrequency(_sequence,_histogram);
        return new(basic.Count,mode,median,frequency,_histogram.Count,basic.Mean,basic.Deviation);
    }
    public int Percentile(uint percentile)=>_sequence.Count==0?0:_sequence[checked((int)((ulong)_sequence.Count*percentile/100))];
    public static int Median(IReadOnlyList<int> sorted)
    {
        if(sorted.Count==0)return 0;var mid=sorted.Count/2;
        return sorted.Count%2==0?RustArithmetic.AddI32(sorted[mid-1],sorted[mid])/2:sorted[mid];
    }
    public static int MedianFrequency(IReadOnlyList<int> sorted,IReadOnlyDictionary<int,int> histogram)
    {
        if(sorted.Count==0)return 0;var mid=sorted.Count/2;
        return sorted.Count%2==0?RustArithmetic.AddI32(histogram.GetValueOrDefault(sorted[mid-1]),histogram.GetValueOrDefault(sorted[mid]))/2:histogram.GetValueOrDefault(sorted[mid]);
    }
}

public sealed record ColorStat(ColorI32 Mean,ColorF64 Deviation);
public sealed class ColorStatBuilder
{
    private readonly SimpleStatBuilder _red=new(),_green=new(),_blue=new();
    public void Add(Color color){_red.Add(color.R);_green.Add(color.G);_blue.Add(color.B);}
    public ColorStat Build()
    {
        var r=_red.Build();var g=_green.Build();var b=_blue.Build();
        return new(new((int)r.Mean,(int)g.Mean,(int)b.Mean),new(r.Deviation,g.Deviation,b.Deviation));
    }
}
