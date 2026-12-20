using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;
using CustomPoint2D = AnAspect.ValueUnions.Generated.CustomPoint2D;
using CustomPointOrInt = AnAspect.ValueUnions.Generated.CustomPointOrInt;
using DecimalOrInt = AnAspect.ValueUnions.Generated.DecimalOrInt;
using GuidOrInt = AnAspect.ValueUnions.Generated.GuidOrInt;

namespace AnAspect.ValueUnions.Benchmarks;

/// <summary>
/// Compares Tier 2 (&gt;8B BitCast: Guid, decimal) and Tier 3 (Explicit Payload: CustomPoint2D)
/// against built-in C# 15 <c>union</c> (which boxes value types into <c>object?</c>).
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class HybridCreateAndSwitchBenchmarks
{
    private static readonly Guid SampleGuid = new("01234567-89AB-CDEF-0123-456789ABCDEF");

    [Benchmark]
    public long ValueUnion_GuidOrInt()
    {
        long acc = 0;
        Guid g = SampleGuid;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            GuidOrInt u = (i & 1) == 0 ? g : i;
            acc += u switch
            {
                Guid id => id.GetHashCode(),
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_GuidOrInt()
    {
        long acc = 0;
        Guid g = SampleGuid;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinGuidOrInt u = (i & 1) == 0 ? g : i;
            acc += u switch
            {
                Guid id => id.GetHashCode(),
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public decimal ValueUnion_DecimalOrInt()
    {
        decimal acc = 0m;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            DecimalOrInt u = (i & 1) == 0 ? (decimal)i * 1.25m : i;
            acc += u switch
            {
                decimal d => d,
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public decimal BuiltinUnion_DecimalOrInt()
    {
        decimal acc = 0m;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinDecimalOrInt u = (i & 1) == 0 ? (decimal)i * 1.25m : i;
            acc += u switch
            {
                decimal d => d,
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public decimal HandyValueUnionVec_DecimalOrInt()
    {
        decimal acc = 0m;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            HandWritten.IntOrDecimalVec u = (i & 1) == 0 ? (decimal)i * 1.25m : i;
            acc += u switch
            {
                decimal d => d,
                int v => v,
            };
        }
        return acc;
    }
    [Benchmark]
    public decimal HandyValueUnionLE_DecimalOrInt()
    {
        decimal acc = 0m;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            HandWritten.DecimalOrIntLE u = (i & 1) == 0 ? (decimal)i * 1.25m : i;
            acc += u switch
            {
                decimal d => d,
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_CustomStructOrInt()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            CustomPointOrInt u = (i & 1) == 0 ? new CustomPoint2D(i, i + 1) : i;
            acc += u switch
            {
                CustomPoint2D p => p.X + p.Y,
                int v => v,
            };
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_CustomStructOrInt()
    {
        long acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinCustomPointOrInt u = (i & 1) == 0 ? new BuiltinCustomPoint2D(i, i + 1) : i;
            acc += u switch
            {
                BuiltinCustomPoint2D p => p.X + p.Y,
                int v => v,
            };
        }
        return acc;
    }
}

/// <summary>
/// Compares non-inlined pass-by-value and array-traversal cost for Tier 2 (Guid, decimal)
/// and Tier 3 (custom unmanaged struct) vs built-in C# 15 <c>union</c>.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class HybridPassAndCopyBenchmarks
{
    private GuidOrInt[] _vuGuid = null!;
    private BuiltinGuidOrInt[] _biGuid = null!;

    private DecimalOrInt[] _vuDecimal = null!;
    private BuiltinDecimalOrInt[] _biDecimal = null!;

    private CustomPointOrInt[] _vuCustom = null!;
    private BuiltinCustomPointOrInt[] _biCustom = null!;

    [GlobalSetup]
    public void Setup()
    {
        int count = BenchmarkData.Count;
        _vuGuid = new GuidOrInt[count];
        _biGuid = new BuiltinGuidOrInt[count];

        _vuDecimal = new DecimalOrInt[count];
        _biDecimal = new BuiltinDecimalOrInt[count];

        _vuCustom = new CustomPointOrInt[count];
        _biCustom = new BuiltinCustomPointOrInt[count];

        Guid g = new("01234567-89AB-CDEF-0123-456789ABCDEF");
        for (int i = 0; i < count; i++)
        {
            if ((i & 1) == 0)
            {
                _vuGuid[i] = g;
                _biGuid[i] = g;
                _vuDecimal[i] = (decimal)i * 1.25m;
                _biDecimal[i] = (decimal)i * 1.25m;
                _vuCustom[i] = new CustomPoint2D(i, i + 1);
                _biCustom[i] = new BuiltinCustomPoint2D(i, i + 1);
            }
            else
            {
                _vuGuid[i] = i;
                _biGuid[i] = i;
                _vuDecimal[i] = i;
                _biDecimal[i] = i;
                _vuCustom[i] = i;
                _biCustom[i] = i;
            }
        }
    }

    [Benchmark]
    public long ValueUnion_GuidOrInt_Pass()
    {
        var arr = _vuGuid;
        long acc = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_GuidOrInt_Pass()
    {
        var arr = _biGuid;
        long acc = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [Benchmark]
    public decimal ValueUnion_DecimalOrInt_Pass()
    {
        var arr = _vuDecimal;
        decimal acc = 0m;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [Benchmark]
    public decimal BuiltinUnion_DecimalOrInt_Pass()
    {
        var arr = _biDecimal;
        decimal acc = 0m;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [Benchmark]
    public long ValueUnion_CustomStructOrInt_Pass()
    {
        var arr = _vuCustom;
        long acc = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [Benchmark]
    public long BuiltinUnion_CustomStructOrInt_Pass()
    {
        var arr = _biCustom;
        long acc = 0;
        for (int i = 0; i < arr.Length; i++)
        {
            acc += Consume(arr[i]);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Consume(GuidOrInt value) => value switch
    {
        Guid g => g.GetHashCode(),
        int v => v,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Consume(BuiltinGuidOrInt value) => value switch
    {
        Guid g => g.GetHashCode(),
        int v => v,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static decimal Consume(DecimalOrInt value) => value switch
    {
        decimal d => d,
        int v => v,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static decimal Consume(BuiltinDecimalOrInt value) => value switch
    {
        decimal d => d,
        int v => v,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Consume(CustomPointOrInt value) => value switch
    {
        CustomPoint2D p => p.X + p.Y,
        int v => v,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long Consume(BuiltinCustomPointOrInt value) => value switch
    {
        BuiltinCustomPoint2D p => p.X + p.Y,
        int v => v,
    };
}
