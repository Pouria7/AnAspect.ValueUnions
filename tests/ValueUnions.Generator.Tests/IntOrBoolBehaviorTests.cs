using System.Runtime.CompilerServices;
using AnAspect.ValueUnions;
using GeneratedIntOrBool = AnAspect.ValueUnions.Generated.IntOrBool;
using HandWrittenIntOrBool = AnAspect.ValueUnions.IntOrBool;

namespace ValueUnions.Generator.Tests;

public abstract class IntOrBoolBehaviorTestsBase<TUnion>
    where TUnion : unmanaged, IUnion, IEquatable<TUnion>
{
    private const int AllocationIterations = 1_000_000;

    protected abstract TUnion FromInt(int value);
    protected abstract TUnion FromBool(bool value);
    protected abstract bool HasValue(TUnion value);
    protected abstract TUnion? NullableFromInt(int value);
    protected abstract bool NullableIsInt(TUnion? value, int expected);
    protected abstract bool TryGetInt(TUnion value, out int result);
    protected abstract bool TryGetBool(TUnion value, out bool result);
    protected abstract string FormatSwitch(TUnion value);
    protected abstract int ConsumeSwitch(TUnion value);
    protected abstract bool IsIntPattern(TUnion value);
    protected abstract bool IsBoolPattern(TUnion value);
    protected abstract bool IsGreaterThanTenPattern(TUnion value);
    protected abstract bool IsNullPattern(TUnion value);
    protected abstract bool IsNotNullPattern(TUnion value);
    protected abstract bool EqualsOperator(TUnion left, TUnion right);
    protected abstract bool NotEqualsOperator(TUnion left, TUnion right);
    protected abstract string SwitchWithNullArm(TUnion value);

    [Fact]
    public void ImplicitConversions_ConstructExpectedCases()
    {
        TUnion ibInt = FromInt(42);
        TUnion ibBool = FromBool(true);

        Assert.True(HasValue(ibInt));
        Assert.Equal(42, ibInt.Value);
        Assert.True(TryGetInt(ibInt, out int iv) && iv == 42);
        Assert.False(TryGetBool(ibInt, out _));

        Assert.True(HasValue(ibBool));
        Assert.Equal(true, ibBool.Value);
        Assert.True(TryGetBool(ibBool, out bool bv) && bv);
        Assert.False(TryGetInt(ibBool, out _));
    }

    [Fact]
    public void ImplicitConversions_WorkForNullableUnionStructs()
    {
        TUnion? maybeInt = NullableFromInt(10);
        Assert.True(NullableIsInt(maybeInt, 10));
    }

    [Fact]
    public void ExhaustiveSwitchExpressions_CompileWithoutDiscardAndReturnExpectedValues()
    {
        Assert.Equal("int:42", FormatSwitch(FromInt(42)));
        Assert.Equal("bool:True", FormatSwitch(FromBool(true)));
    }

    [Fact]
    public void PatternMatching_SupportsIsAndRelationalAndNullPatterns()
    {
        TUnion a = FromInt(15);
        Assert.True(IsIntPattern(a));
        Assert.True(IsGreaterThanTenPattern(a));
        Assert.True(IsNotNullPattern(a));
        Assert.False(IsBoolPattern(a));
    }

    [Fact]
    public void DefaultUnion_HasEmptyStateAndMatchesNullPattern()
    {
        TUnion d = default;

        Assert.False(HasValue(d));
        Assert.Null(d.Value);
        Assert.False(TryGetInt(d, out _));
        Assert.False(TryGetBool(d, out _));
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
    public void DifferentTagsWithIdenticalBitPatterns_AreNotEqual()
    {
        TUnion int1 = FromInt(1);
        TUnion boolTrue = FromBool(true);
        Assert.NotEqual(int1, boolTrue);
        Assert.False(EqualsOperator(int1, boolTrue));
        Assert.True(NotEqualsOperator(int1, boolTrue));

        TUnion empty = default;
        TUnion int0 = FromInt(0);
        TUnion boolFalse = FromBool(false);
        Assert.NotEqual(empty, int0);
        Assert.NotEqual(empty, boolFalse);
        Assert.NotEqual(int0, boolFalse);
    }

    [Fact]
    public void EqualityOperatorsAndHashCodeAndToString_BehaveCorrectly()
    {
        TUnion a = FromInt(123);
        TUnion b = FromInt(123);
        TUnion c = FromBool(false);

        Assert.True(a.Equals(b));
        Assert.True(a.Equals((object)b));
        Assert.True(EqualsOperator(a, b));
        Assert.False(NotEqualsOperator(a, b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.Equal("123", a.ToString());
        Assert.Equal("False", c.ToString());
        Assert.Equal(0, default(TUnion).GetHashCode());
        Assert.False(a.Equals(null));
    }

    [Fact]
    public void OneMillionSwitchIterations_AllocatesZeroBytes()
    {
        _ = RunLoop(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunLoop(AllocationIterations);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private long RunLoop(int count)
    {
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            TUnion u = (i & 1) == 0 ? FromInt(i) : FromBool((i & 2) == 0);
            acc += ConsumeSwitch(u);
        }
        return acc;
    }
}

public sealed class HandWrittenIntOrBoolTests : IntOrBoolBehaviorTestsBase<HandWrittenIntOrBool>
{
    protected override HandWrittenIntOrBool FromInt(int value) => value;
    protected override HandWrittenIntOrBool FromBool(bool value) => value;
    protected override bool HasValue(HandWrittenIntOrBool value) => value.HasValue;
    protected override HandWrittenIntOrBool? NullableFromInt(int value) => value;
    protected override bool NullableIsInt(HandWrittenIntOrBool? value, int expected) => value is int v && v == expected;
    protected override bool TryGetInt(HandWrittenIntOrBool value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetBool(HandWrittenIntOrBool value, out bool result) => value.TryGetValue(out result);
    protected override string FormatSwitch(HandWrittenIntOrBool value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
    };
    protected override int ConsumeSwitch(HandWrittenIntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };
    protected override bool IsIntPattern(HandWrittenIntOrBool value) => value is int;
    protected override bool IsBoolPattern(HandWrittenIntOrBool value) => value is bool;
    protected override bool IsGreaterThanTenPattern(HandWrittenIntOrBool value) => value is > 10;
    protected override bool IsNullPattern(HandWrittenIntOrBool value) => value is null;
    protected override bool IsNotNullPattern(HandWrittenIntOrBool value) => value is not null;
    protected override bool EqualsOperator(HandWrittenIntOrBool left, HandWrittenIntOrBool right) => left == right;
    protected override bool NotEqualsOperator(HandWrittenIntOrBool left, HandWrittenIntOrBool right) => left != right;
    protected override string SwitchWithNullArm(HandWrittenIntOrBool value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        null => "empty",
    };
}

public sealed class GeneratedIntOrBoolTests : IntOrBoolBehaviorTestsBase<GeneratedIntOrBool>
{
    protected override GeneratedIntOrBool FromInt(int value) => value;
    protected override GeneratedIntOrBool FromBool(bool value) => value;
    protected override bool HasValue(GeneratedIntOrBool value) => value.HasValue;
    protected override GeneratedIntOrBool? NullableFromInt(int value) => value;
    protected override bool NullableIsInt(GeneratedIntOrBool? value, int expected) => value is int v && v == expected;
    protected override bool TryGetInt(GeneratedIntOrBool value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetBool(GeneratedIntOrBool value, out bool result) => value.TryGetValue(out result);
    protected override string FormatSwitch(GeneratedIntOrBool value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
    };
    protected override int ConsumeSwitch(GeneratedIntOrBool value) => value switch
    {
        int i => i,
        bool b => b ? 1 : 0,
    };
    protected override bool IsIntPattern(GeneratedIntOrBool value) => value is int;
    protected override bool IsBoolPattern(GeneratedIntOrBool value) => value is bool;
    protected override bool IsGreaterThanTenPattern(GeneratedIntOrBool value) => value is > 10;
    protected override bool IsNullPattern(GeneratedIntOrBool value) => value is null;
    protected override bool IsNotNullPattern(GeneratedIntOrBool value) => value is not null;
    protected override bool EqualsOperator(GeneratedIntOrBool left, GeneratedIntOrBool right) => left == right;
    protected override bool NotEqualsOperator(GeneratedIntOrBool left, GeneratedIntOrBool right) => left != right;
    protected override string SwitchWithNullArm(GeneratedIntOrBool value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        null => "empty",
    };
}
