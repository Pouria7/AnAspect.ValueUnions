using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using IntOrBool = AnAspect.ValueUnions.Generated.IntOrBool;
using IntOrString = AnAspect.ValueUnions.Generated.IntOrString;
using NumericValue = AnAspect.ValueUnions.Generated.NumericValue;

namespace AnAspect.ValueUnions.Benchmarks;

/// <summary>
/// Scenario (c): Passing 1,000,000 union values by value into a non-inlined consumer method.
/// Prevents JIT escape analysis from eliding allocations and exposes struct ABI pass-by-value cost.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class NonInlinedPassBenchmarks
{
    private string[] _strings = null!;

    [GlobalSetup]
    public void Setup()
    {
        _strings = BenchmarkData.StringPool;
    }

    [Benchmark]
    public long ValueUnion_IntOrBool_NoInline()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrBool u = (i & 1) == 0 ? i : (i & 2) == 0;
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrBool_NoInline()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrBool u = (i & 1) == 0 ? i : (i & 2) == 0;
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public double ValueUnion_NumericValue_NoInline()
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
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public double BuiltinUnion_NumericValue_NoInline()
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
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_Mixed_NoInline()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrString u = (i & 1) == 0 ? i : pool[i & 7];
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_Mixed_NoInline()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrString u = (i & 1) == 0 ? i : pool[i & 7];
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_IntOrString_StringsOnly_NoInline()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            IntOrString u = pool[i & 7];
            acc += Consume(u);
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_IntOrString_StringsOnly_NoInline()
    {
        var pool = _strings;
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinIntOrString u = pool[i & 7];
            acc += Consume(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Consume(IntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Consume(BuiltinIntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(NumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(BuiltinNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Consume(IntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Consume(BuiltinIntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };
}
