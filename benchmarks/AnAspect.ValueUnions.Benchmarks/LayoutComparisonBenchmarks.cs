using System.Numerics;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;

namespace AnAspect.ValueUnions.Benchmarks;

/// <summary>
/// Compares 3 union implementations (BitCast/_bits vs LayoutKind.Explicit Payload vs Built-in C# 15 union)
/// for Numeric (int | bool | float) and Vector3 (int | bool | float | Vector3) on creation + read,
/// memory allocations, and JIT-generated machine code.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class LayoutCreateAndReadBenchmarks
{
    [Benchmark]
    public double Numeric_BitCast()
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
    public double Numeric_Explicit()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            ExplicitNumericValue u = (i % 3) switch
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
    public double Numeric_Builtin()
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
    public double Vector3_BitCast()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            VectorValue u = (i & 3) switch
            {
                0 => i,
                1 => (i & 4) == 0,
                2 => i * 0.5f,
                _ => new Vector3(i, i * 0.5f, i * 0.25f),
            };
            acc += u switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
                Vector3 vec => vec.X + vec.Y + vec.Z,
            };
        }
        return acc;
    }

    [Benchmark]
    public double Vector3_Explicit()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            ExplicitVectorValue u = (i & 3) switch
            {
                0 => i,
                1 => (i & 4) == 0,
                2 => i * 0.5f,
                _ => new Vector3(i, i * 0.5f, i * 0.25f),
            };
            acc += u switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
                Vector3 vec => vec.X + vec.Y + vec.Z,
            };
        }
        return acc;
    }

    [Benchmark]
    public double Vector3_Builtin()
    {
        double acc = 0;
        for (int i = 0; i < BenchmarkData.Count; i++)
        {
            BuiltinVectorValue u = (i & 3) switch
            {
                0 => i,
                1 => (i & 4) == 0,
                2 => i * 0.5f,
                _ => new Vector3(i, i * 0.5f, i * 0.25f),
            };
            acc += u switch
            {
                int v => v,
                bool b => b ? 1.0 : 0.0,
                float f => f,
                Vector3 vec => vec.X + vec.Y + vec.Z,
            };
        }
        return acc;
    }
}

/// <summary>
/// Compares struct copy and ABI pass-by-value cost across pre-populated 1,000,000-element arrays
/// using a non-inlined consumer method, isolating copy + switch overhead from creation/boxing.
/// </summary>
[Config(typeof(BenchmarkConfig))]
public class LayoutStructCopyBenchmarks
{
    private NumericValue[] _numericBitCast = null!;
    private ExplicitNumericValue[] _numericExplicit = null!;
    private BuiltinNumericValue[] _numericBuiltin = null!;

    private VectorValue[] _vectorBitCast = null!;
    private ExplicitVectorValue[] _vectorExplicit = null!;
    private BuiltinVectorValue[] _vectorBuiltin = null!;

    [GlobalSetup]
    public void Setup()
    {
        int count = BenchmarkData.Count;
        _numericBitCast = new NumericValue[count];
        _numericExplicit = new ExplicitNumericValue[count];
        _numericBuiltin = new BuiltinNumericValue[count];

        _vectorBitCast = new VectorValue[count];
        _vectorExplicit = new ExplicitVectorValue[count];
        _vectorBuiltin = new BuiltinVectorValue[count];

        for (int i = 0; i < count; i++)
        {
            switch (i % 3)
            {
                case 0:
                    _numericBitCast[i] = i;
                    _numericExplicit[i] = i;
                    _numericBuiltin[i] = i;
                    break;
                case 1:
                    bool b = (i & 1) == 0;
                    _numericBitCast[i] = b;
                    _numericExplicit[i] = b;
                    _numericBuiltin[i] = b;
                    break;
                default:
                    float f = i * 0.5f;
                    _numericBitCast[i] = f;
                    _numericExplicit[i] = f;
                    _numericBuiltin[i] = f;
                    break;
            }

            switch (i & 3)
            {
                case 0:
                    _vectorBitCast[i] = i;
                    _vectorExplicit[i] = i;
                    _vectorBuiltin[i] = i;
                    break;
                case 1:
                    bool b = (i & 4) == 0;
                    _vectorBitCast[i] = b;
                    _vectorExplicit[i] = b;
                    _vectorBuiltin[i] = b;
                    break;
                case 2:
                    float f = i * 0.5f;
                    _vectorBitCast[i] = f;
                    _vectorExplicit[i] = f;
                    _vectorBuiltin[i] = f;
                    break;
                default:
                    var vec = new Vector3(i, i * 0.5f, i * 0.25f);
                    _vectorBitCast[i] = vec;
                    _vectorExplicit[i] = vec;
                    _vectorBuiltin[i] = vec;
                    break;
            }
        }
    }

    [Benchmark]
    public double Numeric_BitCast_Copy()
    {
        var array = _numericBitCast;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            NumericValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [Benchmark]
    public double Numeric_Explicit_Copy()
    {
        var array = _numericExplicit;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            ExplicitNumericValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [Benchmark]
    public double Numeric_Builtin_Copy()
    {
        var array = _numericBuiltin;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            BuiltinNumericValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [Benchmark]
    public double Vector3_BitCast_Copy()
    {
        var array = _vectorBitCast;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            VectorValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [Benchmark]
    public double Vector3_Explicit_Copy()
    {
        var array = _vectorExplicit;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            ExplicitVectorValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [Benchmark]
    public double Vector3_Builtin_Copy()
    {
        var array = _vectorBuiltin;
        double acc = 0;
        for (int i = 0; i < array.Length; i++)
        {
            BuiltinVectorValue copy = array[i];
            acc += Consume(copy);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(NumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(ExplicitNumericValue value) => value switch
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
    private static double Consume(VectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(ExplicitVectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double Consume(BuiltinVectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };
}
