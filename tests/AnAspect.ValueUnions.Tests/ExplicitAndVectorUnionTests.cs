using System.Numerics;
using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions.Tests;

public class ExplicitAndVectorUnionTests
{
    [Fact]
    public void ExplicitNumericValue_AllCasesAndSwitch_MatchNumericValue()
    {
        ExplicitNumericValue empty = default;
        ExplicitNumericValue i = 42;
        ExplicitNumericValue b = true;
        ExplicitNumericValue f = 3.5f;

        Assert.False(empty.HasValue);
        Assert.Null(empty.Value);
        Assert.True(empty is null);
        Assert.Equal(string.Empty, empty.ToString());
        Assert.Throws<SwitchExpressionException>(() => FormatExplicitNumeric(empty));

        Assert.True(i.HasValue);
        Assert.Equal(42, i.Value);
        Assert.True(i.TryGetValue(out int iv) && iv == 42);
        Assert.False(i.TryGetValue(out bool _));
        Assert.False(i.TryGetValue(out float _));
        Assert.Equal("int:42", FormatExplicitNumeric(i));

        Assert.True(b.HasValue);
        Assert.Equal(true, b.Value);
        Assert.True(b.TryGetValue(out bool bv) && bv);
        Assert.Equal("bool:True", FormatExplicitNumeric(b));

        Assert.True(f.HasValue);
        Assert.Equal(3.5f, f.Value);
        Assert.True(f.TryGetValue(out float fv) && fv == 3.5f);
        Assert.Equal("float:3.5", FormatExplicitNumeric(f));
    }

    [Fact]
    public void VectorValue_AllCasesAndSwitch_WorkAsExpected()
    {
        var vec = new Vector3(1.25f, -2.5f, 3.75f);
        VectorValue empty = default;
        VectorValue i = -7;
        VectorValue b = true;
        VectorValue f = 6.25f;
        VectorValue v = vec;

        Assert.False(empty.HasValue);
        Assert.Null(empty.Value);
        Assert.True(empty is null);
        Assert.Equal(string.Empty, empty.ToString());
        Assert.Throws<SwitchExpressionException>(() => FormatVector(empty));

        Assert.True(i.TryGetValue(out int iv) && iv == -7);
        Assert.False(i.TryGetValue(out Vector3 _));
        Assert.Equal("int:-7", FormatVector(i));

        Assert.True(b.TryGetValue(out bool bv) && bv);
        Assert.Equal("bool:True", FormatVector(b));

        Assert.True(f.TryGetValue(out float fv) && fv == 6.25f);
        Assert.Equal("float:6.25", FormatVector(f));

        Assert.True(v.HasValue);
        Assert.Equal(vec, v.Value);
        Assert.True(v.TryGetValue(out Vector3 vv) && vv == vec);
        Assert.False(v.TryGetValue(out int _));
        Assert.Equal(vec.ToString(), v.ToString());
        Assert.Equal("vec:1.25,-2.5,3.75", FormatVector(v));
    }

    [Fact]
    public void ExplicitVectorValue_AllCasesAndSwitch_WorkAsExpected()
    {
        var vec = new Vector3(4.5f, 5.5f, -6.5f);
        ExplicitVectorValue empty = default;
        ExplicitVectorValue i = 19;
        ExplicitVectorValue b = false;
        ExplicitVectorValue f = -2.25f;
        ExplicitVectorValue v = vec;

        Assert.False(empty.HasValue);
        Assert.Null(empty.Value);
        Assert.True(empty is null);
        Assert.Equal(string.Empty, empty.ToString());
        Assert.Throws<SwitchExpressionException>(() => FormatExplicitVector(empty));

        Assert.True(i.TryGetValue(out int iv) && iv == 19);
        Assert.False(i.TryGetValue(out Vector3 _));
        Assert.Equal("int:19", FormatExplicitVector(i));

        Assert.True(b.TryGetValue(out bool bv) && !bv);
        Assert.Equal("bool:False", FormatExplicitVector(b));

        Assert.True(f.TryGetValue(out float fv) && fv == -2.25f);
        Assert.Equal("float:-2.25", FormatExplicitVector(f));

        Assert.True(v.HasValue);
        Assert.Equal(vec, v.Value);
        Assert.True(v.TryGetValue(out Vector3 vv) && vv == vec);
        Assert.False(v.TryGetValue(out float _));
        Assert.Equal(vec.ToString(), v.ToString());
        Assert.Equal("vec:4.5,5.5,-6.5", FormatExplicitVector(v));
    }

    [Fact]
    public void ThreeImplementations_ProduceIdenticalResults_AcrossNumericAndVectorCases()
    {
        for (int idx = 0; idx < 12; idx++)
        {
            double nBit = FormatNumericValueSum((idx % 3) switch
            {
                0 => idx,
                1 => (idx & 1) == 0,
                _ => idx * 0.5f,
            });
            double nExp = FormatExplicitNumericSum((idx % 3) switch
            {
                0 => idx,
                1 => (idx & 1) == 0,
                _ => idx * 0.5f,
            });
            double nBuiltin = FormatBuiltinNumericSum((idx % 3) switch
            {
                0 => idx,
                1 => (idx & 1) == 0,
                _ => idx * 0.5f,
            });

            Assert.Equal(nBuiltin, nBit);
            Assert.Equal(nBuiltin, nExp);

            var vec = new Vector3(idx, idx * 0.5f, idx * 0.25f);
            double vBit = FormatVectorValueSum((idx & 3) switch
            {
                0 => idx,
                1 => (idx & 4) == 0,
                2 => idx * 0.5f,
                _ => vec,
            });
            double vExp = FormatExplicitVectorSum((idx & 3) switch
            {
                0 => idx,
                1 => (idx & 4) == 0,
                2 => idx * 0.5f,
                _ => vec,
            });
            double vBuiltin = FormatBuiltinVectorSum((idx & 3) switch
            {
                0 => idx,
                1 => (idx & 4) == 0,
                2 => idx * 0.5f,
                _ => vec,
            });

            Assert.Equal(vBuiltin, vBit);
            Assert.Equal(vBuiltin, vExp);
        }
    }

    private static string FormatExplicitNumeric(ExplicitNumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
    };

    private static string FormatVector(VectorValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
        Vector3 v => FormattableString.Invariant($"vec:{v.X},{v.Y},{v.Z}"),
    };

    private static string FormatExplicitVector(ExplicitVectorValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
        Vector3 v => FormattableString.Invariant($"vec:{v.X},{v.Y},{v.Z}"),
    };

    private static double FormatNumericValueSum(NumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    private static double FormatExplicitNumericSum(ExplicitNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    private static double FormatBuiltinNumericSum(BuiltinNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };

    private static double FormatVectorValueSum(VectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };

    private static double FormatExplicitVectorSum(ExplicitVectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };

    private static double FormatBuiltinVectorSum(BuiltinVectorValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
        Vector3 v => v.X + v.Y + v.Z,
    };
}
