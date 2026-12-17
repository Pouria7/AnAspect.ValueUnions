using System.Runtime.CompilerServices;
using AnAspect.ValueUnions.Classic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

public class ClassicModeTests
{
    private sealed class ClassicNamed(string name) : IClassicNamed
    {
        public string Name { get; } = name;
    }

    [Fact]
    public void ClassicStructs_DoNotImplementIUnionOrCarryUnionAttribute()
    {
        Type[] classicTypes =
        [
            typeof(IntOrBool),
            typeof(NumericValue),
            typeof(LongOrDouble),
            typeof(IntOrString),
            typeof(StatusOrCode),
            typeof(IntOrClassicNamed),
            typeof(DateOrTimeSpan),
            typeof(GuidOrVector3),
            typeof(ClassicCustomStructUnion),
        ];

        foreach (Type t in classicTypes)
        {
            Assert.False(typeof(IUnion).IsAssignableFrom(t), $"{t.Name} must not implement IUnion in Classic mode.");
            Assert.DoesNotContain(t.GetCustomAttributes(inherit: false), a => a is UnionAttribute);
        }
    }

    [Fact]
    public void ClassicStructs_HaveExpectedSizes()
    {
        Assert.Equal(8, Unsafe.SizeOf<IntOrBool>());
        Assert.Equal(8, Unsafe.SizeOf<NumericValue>());
        Assert.Equal(8, Unsafe.SizeOf<StatusOrCode>());
        Assert.Equal(16, Unsafe.SizeOf<LongOrDouble>());
        Assert.Equal(16, Unsafe.SizeOf<IntOrString>());
        Assert.Equal(16, Unsafe.SizeOf<IntOrClassicNamed>());
        Assert.Equal(16, Unsafe.SizeOf<DateOrTimeSpan>());
        Assert.Equal(24, Unsafe.SizeOf<GuidOrVector3>());
        Assert.Equal(24, Unsafe.SizeOf<ClassicCustomStructUnion>());
    }

    [Fact]
    public void IntOrBool_ClassicHelpersAndMatchWork()
    {
        IntOrBool i = 42;
        IntOrBool b = true;
        IntOrBool empty = default;

        Assert.True(i.HasValue);
        Assert.True(i.IsInt);
        Assert.False(i.IsBool);
        Assert.True(i.TryGetInt(out int iv) && iv == 42);
        Assert.False(i.TryGetBool(out _));

        Assert.True(b.IsBool);
        Assert.True(b.TryGetBool(out bool bv) && bv);

        Assert.False(empty.HasValue);
        Assert.False(empty.IsInt);
        Assert.False(empty.IsBool);
        Assert.Null(empty.Value);

        Assert.Equal("int:42", i.Match(v => $"int:{v}", flag => $"bool:{flag}"));
        Assert.Equal("bool:True", b.Match(v => $"int:{v}", flag => $"bool:{flag}"));
        Assert.Equal("empty", empty.Match(v => $"int:{v}", flag => $"bool:{flag}", () => "empty"));
        Assert.Throws<InvalidOperationException>(() => empty.Match(v => v, flag => flag ? 1 : 0));

        string? actionResult = null;
        b.Match(
            v => actionResult = $"int:{v}",
            flag => actionResult = $"bool:{flag}");
        Assert.Equal("bool:True", actionResult);

        empty.Match(
            _ => actionResult = "int",
            _ => actionResult = "bool",
            () => actionResult = "empty-action");
        Assert.Equal("empty-action", actionResult);

        Assert.Throws<InvalidOperationException>(() => empty.Match(_ => { }, _ => { }));
    }

    [Fact]
    public void NumericValue_ClassicFloatAndDoubleEquality_WorkWithoutUnsafeBitCast()
    {
        NumericValue fPosZero = 0.0f;
        NumericValue fNegZero = -0.0f;
        Assert.True(fPosZero.IsFloat);
        Assert.True(fPosZero.TryGetFloat(out float fv) && fv == 0.0f);
        Assert.Equal(fPosZero, fNegZero);
        Assert.Equal(fPosZero.GetHashCode(), fNegZero.GetHashCode());

        NumericValue fNan1 = float.NaN;
        NumericValue fNan2 = BitConverter.UInt32BitsToSingle(0x7FC0_0001u);
        Assert.Equal(fNan1, fNan2);
        Assert.Equal(fNan1.GetHashCode(), fNan2.GetHashCode());

        LongOrDouble dPosZero = 0.0;
        LongOrDouble dNegZero = -0.0;
        Assert.True(dPosZero.IsDouble);
        Assert.Equal(dPosZero, dNegZero);
        Assert.Equal(dPosZero.GetHashCode(), dNegZero.GetHashCode());

        LongOrDouble dNan1 = double.NaN;
        LongOrDouble dNan2 = BitConverter.UInt64BitsToDouble(0x7FF8_0000_0000_0001ul);
        Assert.Equal(dNan1, dNan2);
        Assert.Equal(dNan1.GetHashCode(), dNan2.GetHashCode());
    }

    [Fact]
    public void IntOrString_And_Enum_And_Interface_WorkInClassicMode()
    {
        IntOrString s = "classic";
        IntOrString nullStr = new((string)null!);
        Assert.True(s.IsString);
        Assert.True(s.TryGetString(out string? sv) && sv == "classic");
        Assert.False(nullStr.HasValue);
        Assert.Equal("s:classic", s.Match(i => $"i:{i}", str => $"s:{str}"));

        StatusOrCode status = ClassicStatus.Ready;
        Assert.True(status.IsClassicStatus);
        Assert.True(status.TryGetClassicStatus(out ClassicStatus st) && st == ClassicStatus.Ready);
        Assert.Equal("Ready", status.Match(x => x.ToString(), code => code.ToString()));

        IClassicNamed item = new ClassicNamed("unity");
        IntOrClassicNamed ifaceUnion = new(item);
        IntOrClassicNamed intUnion = 7;
        IntOrClassicNamed nullIface = new((IClassicNamed)null!);

        Assert.True(ifaceUnion.IsIClassicNamed);
        Assert.True(ifaceUnion.TryGetIClassicNamed(out IClassicNamed? extracted) && ReferenceEquals(item, extracted));
        Assert.False(nullIface.HasValue);
        Assert.Equal("unity", ifaceUnion.Match(i => i.ToString(), n => n.Name));
        Assert.Equal("7", intUnion.Match(i => i.ToString(), n => n.Name));
    }

    [Fact]
    public void ClassicMode_GeneratesAndCompilesUnderCSharp9AndNetStandard21()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace ClassicTest
            {
                [ValueUnion(typeof(int), typeof(bool), typeof(float), typeof(double), typeof(string))]
                public readonly partial struct BigClassicUnion
                {
                }
            }
            """;

        GeneratorDriverRunResult result = SnapshotHelper.RunClassicGenerator(source, LanguageVersion.CSharp9);
        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("ClassicTest.BigClassicUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();

        Assert.Contains("BitConverter.SingleToInt32Bits", code, StringComparison.Ordinal);
        Assert.Contains("BitConverter.DoubleToInt64Bits", code, StringComparison.Ordinal);
        Assert.Contains("public static implicit operator BigClassicUnion(int value)", code, StringComparison.Ordinal);
        Assert.Contains("public TResult Match<TResult>(", code, StringComparison.Ordinal);
        Assert.DoesNotContain("Unsafe.BitCast", code, StringComparison.Ordinal);
        Assert.DoesNotContain("System.Runtime.CompilerServices.Union", code, StringComparison.Ordinal);
        Assert.DoesNotContain("IUnion", code, StringComparison.Ordinal);
    }

    [Fact]
    public void HybridTier2AndTier3_WorkInClassicMode()
    {
        var dtUtc = new DateTime(2026, 6, 15, 10, 30, 0, DateTimeKind.Utc);
        var dtUnspec = new DateTime(2026, 6, 15, 10, 30, 0, DateTimeKind.Unspecified);
        DateOrTimeSpan uDt1 = dtUtc;
        DateOrTimeSpan uDt2 = dtUnspec;
        DateOrTimeSpan uTs = TimeSpan.FromMinutes(45);

        Assert.True(uDt1.IsDateTime);
        Assert.True(uDt1.TryGetDateTime(out DateTime extractedDt) && extractedDt == dtUtc && extractedDt.Kind == DateTimeKind.Utc);
        Assert.Equal(uDt1, uDt2);
        Assert.Equal(uDt1.GetHashCode(), uDt2.GetHashCode());
        Assert.True(uTs.IsTimeSpan);
        Assert.Equal("ts:45", uTs.Match(d => $"dt:{d.Year}", t => $"ts:{t.TotalMinutes}"));

        var guid = new Guid("11223344-5566-7788-99AA-BBCCDDEEFF00");
        var vec = new System.Numerics.Vector3(1.5f, -0.0f, 3.25f);
        var vecPosZero = new System.Numerics.Vector3(1.5f, +0.0f, 3.25f);
        GuidOrVector3 ug = guid;
        GuidOrVector3 uv1 = vec;
        GuidOrVector3 uv2 = vecPosZero;
        GuidOrVector3 ui = 99;

        Assert.True(ug.IsGuid);
        Assert.True(ug.TryGetGuid(out Guid eg) && eg == guid);
        Assert.True(uv1.IsVector3);
        Assert.True(uv1.TryGetVector3(out System.Numerics.Vector3 ev) && ev == vec);
        Assert.Equal(uv1, uv2);
        Assert.Equal(uv1.GetHashCode(), uv2.GetHashCode());
        Assert.Equal("i:99", ui.Match(g => g.ToString(), v => v.ToString(), i => $"i:{i}"));

        var pt = new ClassicPoint(7, 13);
        ClassicCustomStructUnion cp = pt;
        ClassicCustomStructUnion cs = "classic-struct";
        ClassicCustomStructUnion cnull = new((string)null!);

        Assert.True(cp.IsClassicPoint);
        Assert.True(cp.TryGetClassicPoint(out ClassicPoint ept) && ept.X == 7 && ept.Y == 13);
        Assert.True(cs.IsString);
        Assert.False(cnull.HasValue);
        Assert.Equal("pt:20", cp.Match(p => $"pt:{p.X + p.Y}", i => $"i:{i}", s => $"s:{s}"));
        Assert.Equal("s:classic-struct", cs.Match(p => $"pt:{p.X + p.Y}", i => $"i:{i}", s => $"s:{s}"));
    }
}
