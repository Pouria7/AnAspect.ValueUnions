using BenchmarkDotNet.Attributes;
using IntOrBool = AnAspect.ValueUnions.Generated.IntOrBool;
using IntOrString = AnAspect.ValueUnions.Generated.IntOrString;
using NumericValue = AnAspect.ValueUnions.Generated.NumericValue;

namespace AnAspect.ValueUnions.Benchmarks;

/// <summary>
/// Scenario (a): Creating and immediately switching over 1,000,000 union values in a tight loop.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class CreateAndSwitchBenchmarks
{
    private string[] _strings = null!;

    [GlobalSetup]
    public void Setup()
    {
        _strings = BenchmarkData.StringPool;
    }

    [Benchmark]
    public long ValueUnion_IntOrBool()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrBool u = (i & 1) == 0 ? i : (i & 2) == 0;
            acc += u switch
            {
                int v => v,
                bool b => b ? 1 : 0,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrBool()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrBool u = (i & 1) == 0 ? i : (i & 2) == 0;
            acc += u switch
            {
                int v => v,
                bool b => b ? 1 : 0,
            };
        }
        return acc;
    }

    [Benchmark]
    public double ValueUnion_NumericValue()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            NumericValue u = (i % 3) switch
            {
                0 => i,
                1 => (i & 1) == 0,
                _ => i * 0.5f,
            };
            acc += u switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
            };
        }
        return acc;
    }

    [Benchmark]
    public double BuiltinUnion_NumericValue()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinNumericValue u = (i % 3) switch
            {
                0 => i,
                1 => (i & 1) == 0,
                _ => i * 0.5f,
            };
            acc += u switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
            };
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_Mixed()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrString u = (i & 1) == 0 ? i : pool[i & 7];
            acc += u switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_Mixed()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrString u = (i & 1) == 0 ? i : pool[i & 7];
            acc += u switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_StringsOnly()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrString u = pool[i & 7];
            acc += u switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_StringsOnly()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrString u = pool[i & 7];
            acc += u switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }
}
