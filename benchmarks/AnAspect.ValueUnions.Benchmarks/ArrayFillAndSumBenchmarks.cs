using BenchmarkDotNet.Attributes;
using IntOrBool = AnAspect.ValueUnions.Generated.IntOrBool;
using IntOrString = AnAspect.ValueUnions.Generated.IntOrString;
using NumericValue = AnAspect.ValueUnions.Generated.NumericValue;

namespace AnAspect.ValueUnions.Benchmarks;

/// <summary>
/// Scenario (b): Allocating, filling, and summing a 1,000,000-element union array.
/// Exposes both array backing-store footprint and per-element heap boxing.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class ArrayFillAndSumBenchmarks
{
    private string[] _strings = null!;

    [GlobalSetup]
    public void Setup()
    {
        _strings = BenchmarkData.StringPool;
    }

    [Benchmark]
    public long ValueUnion_IntOrBool_Array()
    {
        var array = new IntOrBool[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i & 1) == 0 ? i : (i & 2) == 0;
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                bool b => b ? 1 : 0,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrBool_Array()
    {
        var array = new BuiltinIntOrBool[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i & 1) == 0 ? i : (i & 2) == 0;
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                bool b => b ? 1 : 0,
            };
        }
        return acc;
    }

    [Benchmark]
    public double ValueUnion_NumericValue_Array()
    {
        var array = new NumericValue[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i % 3) switch
            {
                0 => i,
                1 => (i & 1) == 0,
                _ => i * 0.5f,
            };
        }

        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
            };
        }
        return acc;
    }

    [Benchmark]
    public double BuiltinUnion_NumericValue_Array()
    {
        var array = new BuiltinNumericValue[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i % 3) switch
            {
                0 => i,
                1 => (i & 1) == 0,
                _ => i * 0.5f,
            };
        }

        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
            };
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_Mixed_Array()
    {
        var pool = _strings;
        var array = new IntOrString[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i & 1) == 0 ? i : pool[i & 7];
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_Mixed_Array()
    {
        var pool = _strings;
        var array = new BuiltinIntOrString[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = (i & 1) == 0 ? i : pool[i & 7];
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_StringsOnly_Array()
    {
        var pool = _strings;
        var array = new IntOrString[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = pool[i & 7];
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_StringsOnly_Array()
    {
        var pool = _strings;
        var array = new BuiltinIntOrString[BenchmarkData.Count];
        for (int i = 0; i < array.Length; i++)
        {
            array[i] = pool[i & 7];
        }

        long acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            acc += array[i] switch
            {
                int v => v,
                string s => s.Length,
            };
        }
        return acc;
    }
}
