using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions.Tests;

public class AllocationTests
{
    private const int Iterations = 1_000_000;

    [Fact]
    public void CustomIntOrBool_AllocatesZeroBytesOverOneMillionIterations()
    {
        _ = RunCustomIntOrBool(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunCustomIntOrBool(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void BuiltinIntOrBool_BoxesValueCasesOverOneMillionIterations()
    {
        _ = RunBuiltinIntOrBool(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunBuiltinIntOrBool(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.True(allocated > 0, $"Expected built-in union to allocate > 0 bytes, observed {allocated}.");
    }

    [Fact]
    public void CustomNumericValue_AllocatesZeroBytesOverOneMillionIterations()
    {
        _ = RunCustomNumericValue(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = RunCustomNumericValue(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void BuiltinNumericValue_BoxesValueCasesOverOneMillionIterations()
    {
        _ = RunBuiltinNumericValue(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = RunBuiltinNumericValue(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.True(allocated > 0, $"Expected built-in union to allocate > 0 bytes, observed {allocated}.");
    }

    [Fact]
    public void CustomIntOrString_AllocatesZeroBytesOverOneMillionIterations()
    {
        _ = RunCustomIntOrString(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunCustomIntOrString(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void BuiltinIntOrString_BoxesIntCasesOverOneMillionIterations()
    {
        _ = RunBuiltinIntOrString(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunBuiltinIntOrString(Iterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.True(allocated > 0, $"Expected built-in union to allocate > 0 bytes, observed {allocated}.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long RunCustomIntOrBool(int count)
    {
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            IntOrBool u = (i & 1) == 0 ? CreateCustomIntOrBool(i) : CreateCustomIntOrBoolBool((i & 2) == 0);
            acc += ConsumeCustomIntOrBool(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long RunBuiltinIntOrBool(int count)
    {
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            BuiltinIntOrBool u = (i & 1) == 0 ? CreateBuiltinIntOrBool(i) : CreateBuiltinIntOrBoolBool((i & 2) == 0);
            acc += ConsumeBuiltinIntOrBool(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double RunCustomNumericValue(int count)
    {
        double acc = 0;
        for (int i = 0; i < count; i++)
        {
            NumericValue u = (i % 3) switch
            {
                0 => CreateCustomNumericInt(i),
                1 => CreateCustomNumericBool((i & 1) == 0),
                _ => CreateCustomNumericFloat(i * 0.5f),
            };
            acc += ConsumeCustomNumericValue(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double RunBuiltinNumericValue(int count)
    {
        double acc = 0;
        for (int i = 0; i < count; i++)
        {
            BuiltinNumericValue u = (i % 3) switch
            {
                0 => CreateBuiltinNumericInt(i),
                1 => CreateBuiltinNumericBool((i & 1) == 0),
                _ => CreateBuiltinNumericFloat(i * 0.5f),
            };
            acc += ConsumeBuiltinNumericValue(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long RunCustomIntOrString(int count)
    {
        const string sample = "hello";
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            IntOrString u = (i & 1) == 0 ? CreateCustomIntOrString(i) : CreateCustomIntOrStringStr(sample);
            acc += ConsumeCustomIntOrString(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long RunBuiltinIntOrString(int count)
    {
        const string sample = "hello";
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            BuiltinIntOrString u = (i & 1) == 0 ? CreateBuiltinIntOrString(i) : CreateBuiltinIntOrStringStr(sample);
            acc += ConsumeBuiltinIntOrString(u);
        }
        return acc;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntOrBool CreateCustomIntOrBool(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntOrBool CreateCustomIntOrBoolBool(bool value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ConsumeCustomIntOrBool(IntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinIntOrBool CreateBuiltinIntOrBool(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinIntOrBool CreateBuiltinIntOrBoolBool(bool value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ConsumeBuiltinIntOrBool(BuiltinIntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static NumericValue CreateCustomNumericInt(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static NumericValue CreateCustomNumericBool(bool value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static NumericValue CreateCustomNumericFloat(float value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double ConsumeCustomNumericValue(NumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinNumericValue CreateBuiltinNumericInt(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinNumericValue CreateBuiltinNumericBool(bool value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinNumericValue CreateBuiltinNumericFloat(float value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double ConsumeBuiltinNumericValue(BuiltinNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntOrString CreateCustomIntOrString(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static IntOrString CreateCustomIntOrStringStr(string value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ConsumeCustomIntOrString(IntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinIntOrString CreateBuiltinIntOrString(int value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BuiltinIntOrString CreateBuiltinIntOrStringStr(string value) => value;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int ConsumeBuiltinIntOrString(BuiltinIntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };
}
