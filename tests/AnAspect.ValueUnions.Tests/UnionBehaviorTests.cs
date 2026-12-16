using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions.Tests;

public class UnionBehaviorTests
{
    [Fact]
    public void ImplicitConversions_ConstructExpectedCases()
    {
        IntOrBool ibInt = 42;
        IntOrBool ibBool = true;
        NumericValue nvInt = -7;
        NumericValue nvBool = false;
        NumericValue nvFloat = 3.5f;
        IntOrString isInt = 99;
        IntOrString isStr = "hello";

        Assert.True(ibInt.HasValue);
        Assert.Equal(42, ibInt.Value);
        Assert.True(ibInt.TryGetValue(out int iv) && iv == 42);
        Assert.False(ibInt.TryGetValue(out bool _));

        Assert.True(ibBool.HasValue);
        Assert.Equal(true, ibBool.Value);
        Assert.True(ibBool.TryGetValue(out bool bv) && bv);
        Assert.False(ibBool.TryGetValue(out int _));

        Assert.True(nvInt.HasValue);
        Assert.Equal(-7, nvInt.Value);
        Assert.True(nvInt.TryGetValue(out int nvI) && nvI == -7);
        Assert.False(nvInt.TryGetValue(out bool _));
        Assert.False(nvInt.TryGetValue(out float _));

        Assert.True(nvBool.HasValue);
        Assert.Equal(false, nvBool.Value);
        Assert.True(nvBool.TryGetValue(out bool nvB) && !nvB);

        Assert.True(nvFloat.HasValue);
        Assert.Equal(3.5f, nvFloat.Value);
        Assert.True(nvFloat.TryGetValue(out float nvF) && nvF == 3.5f);

        Assert.True(isInt.HasValue);
        Assert.Equal(99, isInt.Value);
        Assert.True(isInt.TryGetValue(out int isI) && isI == 99);
        Assert.False(isInt.TryGetValue(out string? _));

        Assert.True(isStr.HasValue);
        Assert.Equal("hello", isStr.Value);
        Assert.True(isStr.TryGetValue(out string? isS) && isS == "hello");
        Assert.False(isStr.TryGetValue(out int _));
    }

    [Fact]
    public void ImplicitConversions_WorkForNullableUnionStructs()
    {
        IntOrBool? maybeInt = 10;
        NumericValue? maybeFloat = 1.25f;
        IntOrString? maybeStr = "abc";

        Assert.True(maybeInt is 10);
        Assert.True(maybeFloat is float f && f == 1.25f);
        Assert.True(maybeStr is "abc");
    }

    [Fact]
    public void ExhaustiveSwitchExpressions_CompileWithoutDiscardAndReturnExpectedValues()
    {
        Assert.Equal("int:42", FormatIntOrBool(42));
        Assert.Equal("bool:True", FormatIntOrBool(true));

        Assert.Equal("int:-1", FormatNumeric(-1));
        Assert.Equal("bool:False", FormatNumeric(false));
        Assert.Equal("float:2.5", FormatNumeric(2.5f));

        Assert.Equal("int:7", FormatIntOrString(7));
        Assert.Equal("str:world", FormatIntOrString("world"));
    }

    [Fact]
    public void PatternMatching_SupportsIsAndRelationalAndNullPatterns()
    {
        IntOrBool a = 15;
        Assert.True(a is int);
        Assert.True(a is > 10);
        Assert.True(a is not null);
        Assert.False(a is bool);

        NumericValue f = 4.25f;
        Assert.True(f is float val && val == 4.25f);
        Assert.True(f is not null);

        IntOrString s = "union";
        Assert.True(s is string text && text.Length == 5);
        Assert.True(s is not null);
    }

    [Fact]
    public void DefaultUnion_HasEmptyStateAndMatchesNullPattern()
    {
        IntOrBool d1 = default;
        NumericValue d2 = default;
        IntOrString d3 = default;

        Assert.False(d1.HasValue);
        Assert.Null(d1.Value);
        Assert.False(d1.TryGetValue(out int _));
        Assert.False(d1.TryGetValue(out bool _));
        Assert.True(d1 is null);
        Assert.Equal(string.Empty, d1.ToString());

        Assert.False(d2.HasValue);
        Assert.Null(d2.Value);
        Assert.False(d2.TryGetValue(out int _));
        Assert.False(d2.TryGetValue(out bool _));
        Assert.False(d2.TryGetValue(out float _));
        Assert.True(d2 is null);
        Assert.Equal(string.Empty, d2.ToString());

        Assert.False(d3.HasValue);
        Assert.Null(d3.Value);
        Assert.False(d3.TryGetValue(out int _));
        Assert.False(d3.TryGetValue(out string? _));
        Assert.True(d3 is null);
        Assert.Equal(string.Empty, d3.ToString());

        // Passing null! to string constructor also yields empty/null state for consistency.
        IntOrString nullString = new((string)null!);
        Assert.False(nullString.HasValue);
        Assert.Null(nullString.Value);
        Assert.True(nullString is null);
        Assert.Equal(d3, nullString);
    }

    [Fact]
    public void DefaultUnion_ThrowsSwitchExpressionExceptionWhenNullArmOmitted()
    {
        IntOrBool d1 = default;
        NumericValue d2 = default;
        IntOrString d3 = default;

        Assert.Throws<SwitchExpressionException>(() => FormatIntOrBool(d1));
        Assert.Throws<SwitchExpressionException>(() => FormatNumeric(d2));
        Assert.Throws<SwitchExpressionException>(() => FormatIntOrString(d3));

        // With explicit null arm, default matches null cleanly.
        var handled = d2 switch
        {
            int i => $"int:{i}",
            bool b => $"bool:{b}",
            float f => $"float:{f}",
            null => "empty",
        };
        Assert.Equal("empty", handled);
    }

    private static string FormatIntOrBool(IntOrBool value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
    };

    private static string FormatNumeric(NumericValue value) => value switch
    {
        int i => $"int:{i}",
        bool b => $"bool:{b}",
        float f => FormattableString.Invariant($"float:{f}"),
    };

    private static string FormatIntOrString(IntOrString value) => value switch
    {
        int i => $"int:{i}",
        string s => $"str:{s}",
    };
}
