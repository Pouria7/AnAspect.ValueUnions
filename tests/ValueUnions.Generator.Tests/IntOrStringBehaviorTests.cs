using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using AnAspect.ValueUnions;
using GeneratedIntOrString = AnAspect.ValueUnions.Generated.IntOrString;
using HandWrittenIntOrString = AnAspect.ValueUnions.IntOrString;

namespace ValueUnions.Generator.Tests;

public abstract class IntOrStringBehaviorTestsBase<TUnion>
    where TUnion : struct, IUnion, IEquatable<TUnion>
{
    private const int AllocationIterations = 1_000_000;

    protected abstract TUnion FromInt(int value);
    protected abstract TUnion FromString(string value);
    protected abstract TUnion FromNullString();
    protected abstract bool HasValue(TUnion value);
    protected abstract TUnion? NullableFromString(string value);
    protected abstract bool NullableIsString(TUnion? value, string expected);
    protected abstract bool TryGetInt(TUnion value, out int result);
    protected abstract bool TryGetString(TUnion value, [NotNullWhen(true)] out string? result);
    protected abstract string FormatSwitch(TUnion value);
    protected abstract int ConsumeSwitch(TUnion value);
    protected abstract bool IsStringPattern(TUnion value, int expectedLength);
    protected abstract bool IsNullPattern(TUnion value);
    protected abstract bool IsNotNullPattern(TUnion value);
    protected abstract bool EqualsOperator(TUnion left, TUnion right);
    protected abstract bool NotEqualsOperator(TUnion left, TUnion right);
    protected abstract string SwitchWithNullArm(TUnion value);

    [Fact]
    public void ImplicitConversions_ConstructExpectedCases()
    {
        TUnion isInt = FromInt(99);
        TUnion isStr = FromString("hello");

        Assert.True(HasValue(isInt));
        Assert.Equal(99, isInt.Value);
        Assert.True(TryGetInt(isInt, out int iv) && iv == 99);
        Assert.False(TryGetString(isInt, out _));

        Assert.True(HasValue(isStr));
        Assert.Equal("hello", isStr.Value);
        Assert.True(TryGetString(isStr, out string? sv) && sv == "hello");
        Assert.False(TryGetInt(isStr, out _));
    }

    [Fact]
    public void ImplicitConversions_WorkForNullableUnionStructs()
    {
        TUnion? maybeStr = NullableFromString("abc");
        Assert.True(NullableIsString(maybeStr, "abc"));
    }

    [Fact]
    public void ExhaustiveSwitchExpressions_CompileWithoutDiscardAndReturnExpectedValues()
    {
        Assert.Equal("int:7", FormatSwitch(FromInt(7)));
        Assert.Equal("str:world", FormatSwitch(FromString("world")));
    }

    [Fact]
    public void PatternMatching_SupportsIsAndNullPatterns()
    {
        TUnion s = FromString("union");
        Assert.True(IsStringPattern(s, 5));
        Assert.True(IsNotNullPattern(s));
        Assert.False(IsNullPattern(s));
    }

    [Fact]
    public void DefaultAndNullStringConstructor_HaveEmptyStateAndMatchNullPattern()
    {
        TUnion d = default;

        Assert.False(HasValue(d));
        Assert.Null(d.Value);
        Assert.False(TryGetInt(d, out _));
        Assert.False(TryGetString(d, out _));
        Assert.True(IsNullPattern(d));
        Assert.Equal(string.Empty, d.ToString());
        Assert.Equal(0, d.GetHashCode());

        TUnion nullString = FromNullString();
        Assert.False(HasValue(nullString));
        Assert.Null(nullString.Value);
        Assert.True(IsNullPattern(nullString));
        Assert.Equal(d, nullString);
        Assert.True(EqualsOperator(d, nullString));
    }

    [Fact]
    public void DefaultUnion_ThrowsSwitchExpressionExceptionWhenNullArmOmitted()
    {
        TUnion d = default;

        Assert.Throws<SwitchExpressionException>(() => FormatSwitch(d));
        Assert.Equal("empty", SwitchWithNullArm(d));
    }

    [Fact]
    public void StructSize_IsSixteenBytesOn64Bit()
    {
        Assert.Equal(16, Unsafe.SizeOf<TUnion>());
    }

    [Fact]
    public void DifferentTagsWithZeroPayload_AreNotEqual()
    {
        TUnion empty = default;
        TUnion int0 = FromInt(0);

        Assert.NotEqual(empty, int0);
        Assert.True(NotEqualsOperator(empty, int0));
    }

    [Fact]
    public void OrdinalEqualityAndHashCode_WorkForDistinctStringInstances()
    {
        string s1 = new("test-value".ToCharArray());
        string s2 = new("test-value".ToCharArray());
        Assert.False(ReferenceEquals(s1, s2));

        TUnion a = FromString(s1);
        TUnion b = FromString(s2);
        TUnion c = FromString("other");

        Assert.Equal(a, b);
        Assert.True(EqualsOperator(a, b));
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
        Assert.True(NotEqualsOperator(a, c));
        Assert.Equal("test-value", a.ToString());
        Assert.Equal("-5", FromInt(-5).ToString());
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
        const string sample = "hello";
        long acc = 0;
        for (int i = 0; i < count; i++)
        {
            TUnion u = (i & 1) == 0 ? FromInt(i) : FromString(sample);
            acc += ConsumeSwitch(u);
        }
        return acc;
    }
}

public sealed class HandWrittenIntOrStringTests : IntOrStringBehaviorTestsBase<HandWrittenIntOrString>
{
    protected override HandWrittenIntOrString FromInt(int value) => value;
    protected override HandWrittenIntOrString FromString(string value) => value;
    protected override HandWrittenIntOrString FromNullString() => new((string)null!);
    protected override bool HasValue(HandWrittenIntOrString value) => value.HasValue;
    protected override HandWrittenIntOrString? NullableFromString(string value) => value;
    protected override bool NullableIsString(HandWrittenIntOrString? value, string expected) => value is string s && s == expected;
    protected override bool TryGetInt(HandWrittenIntOrString value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetString(HandWrittenIntOrString value, [NotNullWhen(true)] out string? result) => value.TryGetValue(out result);
    protected override string FormatSwitch(HandWrittenIntOrString value) => value switch
    {
        int i => $"int:{i}",
        string s => $"str:{s}",
    };
    protected override int ConsumeSwitch(HandWrittenIntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };
    protected override bool IsStringPattern(HandWrittenIntOrString value, int expectedLength) => value is string s && s.Length == expectedLength;
    protected override bool IsNullPattern(HandWrittenIntOrString value) => value is null;
    protected override bool IsNotNullPattern(HandWrittenIntOrString value) => value is not null;
    protected override bool EqualsOperator(HandWrittenIntOrString left, HandWrittenIntOrString right) => left == right;
    protected override bool NotEqualsOperator(HandWrittenIntOrString left, HandWrittenIntOrString right) => left != right;
    protected override string SwitchWithNullArm(HandWrittenIntOrString value) => value switch
    {
        int i => $"int:{i}",
        string s => $"str:{s}",
        null => "empty",
    };
}

public sealed class GeneratedIntOrStringTests : IntOrStringBehaviorTestsBase<GeneratedIntOrString>
{
    protected override GeneratedIntOrString FromInt(int value) => value;
    protected override GeneratedIntOrString FromString(string value) => value;
    protected override GeneratedIntOrString FromNullString() => new((string)null!);
    protected override bool HasValue(GeneratedIntOrString value) => value.HasValue;
    protected override GeneratedIntOrString? NullableFromString(string value) => value;
    protected override bool NullableIsString(GeneratedIntOrString? value, string expected) => value is string s && s == expected;
    protected override bool TryGetInt(GeneratedIntOrString value, out int result) => value.TryGetValue(out result);
    protected override bool TryGetString(GeneratedIntOrString value, [NotNullWhen(true)] out string? result) => value.TryGetValue(out result);
    protected override string FormatSwitch(GeneratedIntOrString value) => value switch
    {
        int i => $"int:{i}",
        string s => $"str:{s}",
    };
    protected override int ConsumeSwitch(GeneratedIntOrString value) => value switch
    {
        int i => i,
        string s => s.Length,
    };
    protected override bool IsStringPattern(GeneratedIntOrString value, int expectedLength) => value is string s && s.Length == expectedLength;
    protected override bool IsNullPattern(GeneratedIntOrString value) => value is null;
    protected override bool IsNotNullPattern(GeneratedIntOrString value) => value is not null;
    protected override bool EqualsOperator(GeneratedIntOrString left, GeneratedIntOrString right) => left == right;
    protected override bool NotEqualsOperator(GeneratedIntOrString left, GeneratedIntOrString right) => left != right;
    protected override string SwitchWithNullArm(GeneratedIntOrString value) => value switch
    {
        int i => $"int:{i}",
        string s => $"str:{s}",
        null => "empty",
    };
}
