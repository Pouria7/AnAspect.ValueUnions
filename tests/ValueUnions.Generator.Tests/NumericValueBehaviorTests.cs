using System.Runtime.CompilerServices;
using AnAspect.ValueUnions;
using GeneratedNumericValue = AnAspect.ValueUnions.Generated.NumericValue;
using HandWrittenNumericValue = AnAspect.ValueUnions.NumericValue;

namespace ValueUnions.Generator.Tests;

public abstract class NumericValueBehaviorTestsBase<TUnion>
    where TUnion : unmanaged, IUnion, IEquatable<TUnion>
{
    private const int AllocationIterations = 1_000_000;

    protected abstract TUnion FromInt(int value);
    protected abstract TUnion FromBool(bool value);
    protected abstract TUnion FromFloat(float value);
    protected abstract bool HasValue(TUnion value);
    protected abstract TUnion? NullableFromFloat(float value);
    protected abstract bool NullableIsFloat(TUnion? value, float expected);
    protected abstract bool TryGetInt(TUnion value, out int result);
    protected abstract bool TryGetBool(TUnion value, out bool result);
    protected abstract bool TryGetFloat(TUnion value, out float result);
    protected abstract string FormatSwitch(TUnion value);
    protected abstract double ConsumeSwitch(TUnion value);
    protected abstract bool IsFloatPattern(TUnion value, float expected);
    protected abstract bool IsNullPattern(TUnion value);
    protected abstract bool IsNotNullPattern(TUnion value);
    protected abstract bool EqualsOperator(TUnion left, TUnion right);
    protected abstract bool NotEqualsOperator(TUnion left, TUnion right);
    protected abstract string SwitchWithNullArm(TUnion value);

    [Fact]
    public void ImplicitConversions_ConstructExpectedCases()
    {
        TUnion nvInt = FromInt(-7);
        TUnion nvBool = FromBool(false);
        TUnion nvFloat = FromFloat(3.5f);

        Assert.True(HasValue(nvInt));
        Assert.Equal(-7, nvInt.Value);
        Assert.True(TryGetInt(nvInt, out int iv) && iv == -7);
        Assert.False(TryGetBool(nvInt, out _));
        Assert.False(TryGetFloat(nvInt, out _));

        Assert.True(HasValue(nvBool));
        Assert.Equal(false, nvBool.Value);
        Assert.True(TryGetBool(nvBool, out bool bv) && !bv);
        Assert.False(TryGetInt(nvBool, out _));
        Assert.False(TryGetFloat(nvBool, out _));

        Assert.True(HasValue(nvFloat));
        Assert.Equal(3.5f, nvFloat.Value);
        Assert.True(TryGetFloat(nvFloat, out float fv) && fv == 3.5f);
        Assert.False(TryGetInt(nvFloat, out _));
        Assert.False(TryGetBool(nvFloat, out _));
    }

    [Fact]
    public void ImplicitConversions_WorkForNullableUnionStructs()
    {
        TUnion? maybeFloat = NullableFromFloat(1.25f);
        Assert.True(NullableIsFloat(maybeFloat, 1.25f));
    }

    [Fact]
    public void ExhaustiveSwitchExpressions_CompileWithoutDiscardAndReturnExpectedValues()
    {
        Assert.Equal("int:-1", FormatSwitch(FromInt(-1)));
        Assert.Equal("bool:False", FormatSwitch(FromBool(false)));
        Assert.Equal("float:2.5", FormatSwitch(FromFloat(2.5f)));
    }

    [Fact]
    public void PatternMatching_SupportsIsAndNullPatterns()
    {
        TUnion f = FromFloat(4.25f);
        Assert.True(IsFloatPattern(f, 4.25f));
        Assert.True(IsNotNullPattern(f));
        Assert.False(IsNullPattern(f));
    }

    [Fact]
    public void DefaultUnion_HasEmptyStateAndMatchesNullPattern()
    {
        TUnion d = default;

        Assert.False(HasValue(d));
        Assert.Null(d.Value);
        Assert.False(TryGetInt(d, out _));
        Assert.False(TryGetBool(d, out _));
        Assert.False(TryGetFloat(d, out _));
        Assert.True(IsNullPattern(d));
        Assert.Equal(string.Empty, d.ToString());
    }

    [Fact]
    public void DefaultUnion_ThrowsSwitchExpressionExceptionWhenNullArmOmitted()
    {
        TUnion d = default;

        Assert.Throws<SwitchExpressionException>(() => FormatSwitch(d));
        Assert.Equal("empty", SwitchWithNullArm(d));
    }

    [Fact]
    public void StructSize_IsEightBytesAndUnmanaged()
    {
        Assert.Equal(8, Unsafe.SizeOf<TUnion>());
        Assert.Equal(8, SizeOfUnmanaged<TUnion>());
    }

    private static int SizeOfUnmanaged<T>() where T : unmanaged => Unsafe.SizeOf<T>();

    [Fact]
    public void SignedZero_IsEqualAndHasSameHashCode()
    {
        float posZero = 0.0f;
        float negZero = -0.0f;

        Assert.NotEqual(
            BitConverter.SingleToUInt32Bits(posZero),
            BitConverter.SingleToUInt32Bits(negZero));

        TUnion a = FromFloat(posZero);
        TUnion b = FromFloat(negZero);

        Assert.True(a.Equals(b));
        Assert.True(EqualsOperator(a, b));
        Assert.False(NotEqualsOperator(a, b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void NaN_IsEqualAcrossPayloadsAndHasSameHashCode()
    {
        float canonicalNaN = float.NaN;
        float payloadNaN = BitConverter.UInt32BitsToSingle(0x7FC0_0001u);

        Assert.True(float.IsNaN(payloadNaN));
        Assert.NotEqual(
            BitConverter.SingleToUInt32Bits(canonicalNaN),
            BitConverter.SingleToUInt32Bits(payloadNaN));

        TUnion a = FromFloat(canonicalNaN);
        TUnion b = FromFloat(payloadNaN);

        Assert.True(a.Equals(b));
        Assert.True(EqualsOperator(a, b));
        Assert.False(NotEqualsOperator(a, b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void DifferentTagsWithIdenticalBitPatterns_AreNotEqual()
    {
        float subnormal1 = BitConverter.UInt32BitsToSingle(1u);
        TUnion int1 = FromInt(1);
        TUnion boolTrue = FromBool(true);
        TUnion float1 = FromFloat(subnormal1);

        Assert.NotEqual(int1, boolTrue);
        Assert.NotEqual(int1, float1);
        Assert.NotEqual(boolTrue, float1);
        Assert.True(NotEqualsOperator(int1, boolTrue));
        Assert.True(NotEqualsOperator(int1, float1));
        Assert.True(NotEqualsOperator(boolTrue, float1));

        TUnion empty = default;
        TUnion int0 = FromInt(0);
        TUnion boolFalse = FromBool(false);
        TUnion float0 = FromFloat(0.0f);

        Assert.NotEqual(empty, int0);
        Assert.NotEqual(empty, boolFalse);
        Assert.NotEqual(empty, float0);
        Assert.NotEqual(int0, boolFalse);
        Assert.NotEqual(int0, float0);
        Assert.NotEqual(boolFalse, float0);
    }

    [Fact]
    public void ToStringAndHashCode_BehaveCorrectly()
    {
        Assert.Equal("-42", FromInt(-42).ToString());
        Assert.Equal("True", FromBool(true).ToString());
        Assert.Equal(3.5f.ToString(), FromFloat(3.5f).ToString());
        Assert.Equal(0, default(TUnion).GetHashCode());
        Assert.Equal(FromInt(123).GetHashCode(), FromInt(123).GetHashCode());
        Assert.False(FromFloat(1.0f).Equals(null));
    }

    [Fact]
    public void OneMillionSwitchIterations_AllocatesZeroBytes()
    {
        _ = RunLoop(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = RunLoop(AllocationIterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private double RunLoop(int count)
    {
        double acc = 0;
        for (int i = 0; i < count; i++)
        {
            TUnion u = (i % 3) switch
            {
                0 => FromInt(i),
                1 => FromBool((i & 1) == 0),
                _ => FromFloat(i * 0.5f),
            };
            acc += ConsumeSwitch(u);
        }
        return acc;
    }
}

public sealed class HandWrittenNumericValueTests : NumericValueBehaviorTestsBase<HandWrittenNumericValue>
{
    protected override HandWrittenNumericValue FromInt(int value) => value;
    protected override HandWrittenNumericValue FromBool(bool value) => value;
    protected override HandWrittenNumericValue FromFloat(float value) => value;
    protected override bool HasValue(HandWrittenNumericValue value) => value.HasValue;
    protected override HandWrittenNumericValue? NullableFromFloat(float value) => value;
    protected override bool NullableIsFloat(HandWrittenNumericValue? value, float expected) => value is float f && f == expected;
    protected override bool TryGetInt(HandWrittenNumericValue value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetBool(HandWrittenNumericValue value, out bool result) => value.TryGetValue(out result);
    protected override bool TryGetFloat(HandWrittenNumericValue value, out float result) => value.TryGetValue(out result);
    protected override string FormatSwitch(HandWrittenNumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
    };
    protected override double ConsumeSwitch(HandWrittenNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };
    protected override bool IsFloatPattern(HandWrittenNumericValue value, float expected) => value is float f && f == expected;
    protected override bool IsNullPattern(HandWrittenNumericValue value) => value is null;
    protected override bool IsNotNullPattern(HandWrittenNumericValue value) => value is not null;
    protected override bool EqualsOperator(HandWrittenNumericValue left, HandWrittenNumericValue right) => left == right;
    protected override bool NotEqualsOperator(HandWrittenNumericValue left, HandWrittenNumericValue right) => left != right;
    protected override string SwitchWithNullArm(HandWrittenNumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
        null => "empty",
    };
}

public sealed class GeneratedNumericValueTests : NumericValueBehaviorTestsBase<GeneratedNumericValue>
{
    protected override GeneratedNumericValue FromInt(int value) => value;
    protected override GeneratedNumericValue FromBool(bool value) => value;
    protected override GeneratedNumericValue FromFloat(float value) => value;
    protected override bool HasValue(GeneratedNumericValue value) => value.HasValue;
    protected override GeneratedNumericValue? NullableFromFloat(float value) => value;
    protected override bool NullableIsFloat(GeneratedNumericValue? value, float expected) => value is float f && f == expected;
    protected override bool TryGetInt(GeneratedNumericValue value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetBool(GeneratedNumericValue value, out bool result) => value.TryGetValue(out result);
    protected override bool TryGetFloat(GeneratedNumericValue value, out float result) => value.TryGetValue(out result);
    protected override string FormatSwitch(GeneratedNumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
    };
    protected override double ConsumeSwitch(GeneratedNumericValue value) => value switch
    {
        int i => i,
        bool b => b ? 1.0 : 0.0,
        float f => f,
    };
    protected override bool IsFloatPattern(GeneratedNumericValue value, float expected) => value is float f && f == expected;
    protected override bool IsNullPattern(GeneratedNumericValue value) => value is null;
    protected override bool IsNotNullPattern(GeneratedNumericValue value) => value is not null;
    protected override bool EqualsOperator(GeneratedNumericValue left, GeneratedNumericValue right) => left == right;
    protected override bool NotEqualsOperator(GeneratedNumericValue left, GeneratedNumericValue right) => left != right;
    protected override string SwitchWithNullArm(GeneratedNumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
        null => "empty",
    };
}
