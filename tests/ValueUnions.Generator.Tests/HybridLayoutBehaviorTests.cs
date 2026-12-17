using System.Numerics;
using System.Runtime.CompilerServices;
using AnAspect.ValueUnions.Generated;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

public class HybridLayoutBehaviorTests
{
    private static int SizeOfUnmanaged<T>() where T : unmanaged => Unsafe.SizeOf<T>();

    [Fact]
    public void Tier2UpTo8Bytes_LayoutRoundTripsAndDateTimeEquality()
    {
        Assert.Equal(16, Unsafe.SizeOf<DateOrInt>());
        Assert.Equal(16, SizeOfUnmanaged<DateOrInt>());

        var dtUtc = new DateTime(2026, 12, 17, 15, 0, 0, DateTimeKind.Utc);
        var dtUnspec = new DateTime(2026, 12, 17, 15, 0, 0, DateTimeKind.Unspecified);
        var ts = TimeSpan.FromHours(5.5);
        var dOnly = new DateOnly(2026, 12, 17);
        var tOnly = new TimeOnly(19, 45, 30);
        var v2 = new Vector2(3.5f, -7.25f);

        DateOrInt uDt = dtUtc;
        DateOrInt uDtUnspec = dtUnspec;
        DateOrInt uTs = ts;
        DateOrInt uDateOnly = dOnly;
        DateOrInt uTimeOnly = tOnly;
        DateOrInt uV2 = v2;
        DateOrInt uInt = -42;

        Assert.True(uDt.TryGetValue(out DateTime outDt) && outDt == dtUtc && outDt.Kind == DateTimeKind.Utc);
        Assert.True(uTs.TryGetValue(out TimeSpan outTs) && outTs == ts);
        Assert.True(uDateOnly.TryGetValue(out DateOnly outDateOnly) && outDateOnly == dOnly);
        Assert.True(uTimeOnly.TryGetValue(out TimeOnly outTimeOnly) && outTimeOnly == tOnly);
        Assert.True(uV2.TryGetValue(out Vector2 outV2) && outV2 == v2);
        Assert.True(uInt.TryGetValue(out int outInt) && outInt == -42);

        // DateTime.Equals ignores DateTimeKind when Ticks match
        Assert.Equal(uDt, uDtUnspec);
        Assert.Equal(uDt.GetHashCode(), uDtUnspec.GetHashCode());

        // Pattern switch via [Union]
        string switched = uV2 switch
        {
            DateTime d => $"dt:{d:O}",
            TimeSpan s => $"ts:{s}",
            DateOnly doVal => $"d:{doVal}",
            TimeOnly toVal => $"t:{toVal}",
            Vector2 vec => FormattableString.Invariant($"v2:{vec.X},{vec.Y}"),
            int i => $"i:{i}",
        };
        Assert.Equal("v2:3.5,-7.25", switched);
    }

    [Fact]
    public void Tier2Over8Bytes_DecimalGuidDateTimeOffsetInt128Vector3_WorkWithoutExplicitLayout()
    {
        Assert.Equal(24, Unsafe.SizeOf<GuidOrDecimal>());
        Assert.Equal(24, SizeOfUnmanaged<GuidOrDecimal>());
        Assert.Equal(24, Unsafe.SizeOf<VectorUnion>());
        Assert.Equal(24, SizeOfUnmanaged<VectorUnion>());
        Assert.Equal(32, Unsafe.SizeOf<MixedTier2Ref>());

        var guid = new Guid("01234567-89AB-CDEF-0123-456789ABCDEF");
        var dtoUtc = new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);
        var dtoPlus2 = new DateTimeOffset(2026, 12, 17, 14, 0, 0, TimeSpan.FromHours(2));
        Int128 i128 = new Int128(0x1122334455667788, 0x99AABBCCDDEEFF00);
        UInt128 u128 = new UInt128(0xFFEEDDCCBBAA9988, 0x7766554433221100);

        GuidOrDecimal uGuid = guid;
        GuidOrDecimal uDec1 = 1.0m;
        GuidOrDecimal uDec2 = 1.00m;
        GuidOrDecimal uDto1 = dtoUtc;
        GuidOrDecimal uDto2 = dtoPlus2;
        GuidOrDecimal uI128 = i128;
        GuidOrDecimal uU128 = u128;

        Assert.True(uGuid.TryGetValue(out Guid outGuid) && outGuid == guid);
        Assert.True(uDec1.TryGetValue(out decimal outDec) && outDec == 1.0m);
        Assert.True(uI128.TryGetValue(out Int128 outI128) && outI128 == i128);
        Assert.True(uU128.TryGetValue(out UInt128 outU128) && outU128 == u128);

        // EqualityComparer<decimal>.Default treats 1.0m and 1.00m as equal despite distinct scale bits
        Assert.Equal(uDec1, uDec2);
        Assert.Equal(uDec1.GetHashCode(), uDec2.GetHashCode());

        // EqualityComparer<DateTimeOffset>.Default compares UTC instant regardless of offset
        Assert.Equal(uDto1, uDto2);
        Assert.Equal(uDto1.GetHashCode(), uDto2.GetHashCode());

        // 12-byte Vector3 must round-trip without Unsafe.BitCast NotSupportedException
        var v3PosZero = new Vector3(1.0f, +0.0f, -2.5f);
        var v3NegZero = new Vector3(1.0f, -0.0f, -2.5f);
        var v3Nan1 = new Vector3(float.NaN, 1f, 2f);
        var v3Nan2 = new Vector3(BitConverter.UInt32BitsToSingle(0x7FC0_0001u), 1f, 2f);
        var v4 = new Vector4(1f, 2f, 3f, 4f);
        var quat = new Quaternion(0.1f, 0.2f, 0.3f, 0.9f);

        VectorUnion uV3 = v3PosZero;
        VectorUnion uV3Neg = v3NegZero;
        VectorUnion uV4 = v4;
        VectorUnion uQuat = quat;

        Assert.True(uV3.TryGetValue(out Vector3 outV3) && outV3 == v3PosZero);
        Assert.True(uV4.TryGetValue(out Vector4 outV4) && outV4 == v4);
        Assert.True(uQuat.TryGetValue(out Quaternion outQuat) && outQuat == quat);
        Assert.Equal(uV3, uV3Neg);
        Assert.Equal(uV3.GetHashCode(), uV3Neg.GetHashCode());
        Assert.Equal((VectorUnion)v3Nan1, (VectorUnion)v3Nan2);
        Assert.Equal(((VectorUnion)v3Nan1).GetHashCode(), ((VectorUnion)v3Nan2).GetHashCode());

        // Mixed Tier 2 + string
        MixedTier2Ref mGuid = guid;
        MixedTier2Ref mVec = v3PosZero;
        MixedTier2Ref mStr = "hybrid-ref";
        MixedTier2Ref mNull = new((string)null!);
        Assert.True(mGuid.TryGetValue(out Guid mg) && mg == guid);
        Assert.True(mVec.TryGetValue(out Vector3 mv) && mv == v3PosZero);
        Assert.True(mStr.TryGetValue(out string? ms) && ms == "hybrid-ref");
        Assert.False(mNull.HasValue);

        // Zero allocation in 1M-iteration loop
        _ = RunTier2Loop(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        decimal total = RunTier2Loop(1_000_000);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(total > 0m);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static decimal RunTier2Loop(int count)
    {
        decimal acc = 0m;
        Guid g = new("01234567-89AB-CDEF-0123-456789ABCDEF");
        for (int i = 0; i < count; i++)
        {
            GuidOrDecimal u = (i & 1) == 0 ? (decimal)i : g;
            acc += u switch
            {
                decimal d => d,
                Guid => 1m,
                DateTimeOffset => 0m,
                Int128 => 0m,
                UInt128 => 0m,
                int v => v,
            };
        }
        return acc;
    }

    [Fact]
    public void Tier3CustomUnmanagedStructs_RoundTripEqualityGenericNativeAndZeroAlloc()
    {
        var pt = new CustomPoint2D(10, 20);
        var metric = new MutableMetric { Id = 7, Value = 3.5 };
        CustomStructUnion uPt = pt;
        CustomStructUnion uMetric = metric;
        CustomStructUnion uInt = -99;
        CustomStructUnion uStr = "tier3";
        CustomStructUnion uNull = new((string)null!);
        CustomStructUnion uEmpty = default;

        Assert.True(uPt.TryGetValue(out CustomPoint2D outPt) && outPt == pt);
        Assert.True(uMetric.TryGetValue(out MutableMetric outMetric) && outMetric.Id == 7 && outMetric.Value == 3.5);
        Assert.True(uInt.TryGetValue(out int outInt) && outInt == -99);
        Assert.True(uStr.TryGetValue(out string? outStr) && outStr == "tier3");
        Assert.False(uNull.HasValue);
        Assert.False(uEmpty.HasValue);
        Assert.NotNull(uMetric.ToString());
        Assert.Equal(string.Empty, uEmpty.ToString());

        // Custom equality comparer must be respected (distinct IgnoredTag bits still compare equal)
        CustomEqualityUnion eq1 = new CaseInsensitiveCode(42, 1);
        CustomEqualityUnion eq2 = new CaseInsensitiveCode(42, 999);
        CustomEqualityUnion eq3 = new CaseInsensitiveCode(43, 1);
        Assert.Equal(eq1, eq2);
        Assert.Equal(eq1.GetHashCode(), eq2.GetHashCode());
        Assert.NotEqual(eq1, eq3);

        // Closed generic unmanaged structs
        var pInt = new UnmanagedPair<int>(1, 2);
        var pLong = new UnmanagedPair<long>(100L, 200L);
        GenericStructUnion g1 = pInt;
        GenericStructUnion g2 = pLong;
        Assert.True(g1.TryGetValue(out UnmanagedPair<int> outPInt) && outPInt == pInt);
        Assert.True(g2.TryGetValue(out UnmanagedPair<long> outPLong) && outPLong == pLong);

        // nint / nuint
        NativeIntUnion ni = (nint)(-123);
        NativeIntUnion nui = (nuint)456;
        Assert.True(ni.TryGetValue(out nint outNi) && outNi == (nint)(-123));
        Assert.True(nui.TryGetValue(out nuint outNui) && outNui == (nuint)456);

        // Zero allocation in 1M-iteration switch loop
        _ = RunTier3Loop(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long sum = RunTier3Loop(1_000_000);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(sum > 0);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static long RunTier3Loop(int count)
    {
        long acc = 0;
        for (int i = 0; i < count; i++)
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SimulatedUnityTypes_MatchTier2WithoutExplicitLayoutOrUnityDependencies(bool classicMode)
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace UnityEngine
            {
                public struct Color32 { public byte r, g, b, a; }
                public struct Vector2 { public float x, y; }
                public struct Vector3 { public float x, y, z; }
                public struct Vector4 { public float x, y, z, w; }
                public struct Quaternion { public float x, y, z, w; }
                public struct Color { public float r, g, b, a; }
            }

            namespace Unity.Mathematics
            {
                public struct float2 { public float x, y; }
                public struct float3 { public float x, y, z; }
                public struct float4 { public float x, y, z, w; }
                public struct quaternion { public float x, y, z, w; }
            }

            namespace UnityTest
            {
                [ValueUnion(typeof(UnityEngine.Color32), typeof(UnityEngine.Vector2), typeof(Unity.Mathematics.float2), typeof(int))]
                public readonly partial struct CompactUnityUnion
                {
                }

                [ValueUnion(
                    typeof(UnityEngine.Vector3),
                    typeof(UnityEngine.Vector4),
                    typeof(UnityEngine.Quaternion),
                    typeof(UnityEngine.Color),
                    typeof(Unity.Mathematics.float3),
                    typeof(Unity.Mathematics.float4),
                    typeof(Unity.Mathematics.quaternion))]
                public readonly partial struct WideUnityUnion
                {
                }
            }
            """;

        var result = classicMode
            ? RunClassicWithDiagnostics(source)
            : SnapshotHelper.RunGeneratorWithDiagnostics(source);

        Assert.DoesNotContain(result.GeneratorDiagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.DoesNotContain(result.GeneratorDiagnostics, d => d.Id == "VU006" && d.GetMessage().Contains("CompactUnityUnion", StringComparison.Ordinal));
        Diagnostic wideWarn = Assert.Single(result.GeneratorDiagnostics, d => d.Id == "VU006");
        Assert.Contains("WideUnityUnion", wideWarn.GetMessage(), StringComparison.Ordinal);
        Assert.Empty(result.CompilationDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        string compactCode = Assert.Single(result.RunResult.GeneratedTrees, t => t.FilePath.EndsWith("UnityTest.CompactUnityUnion.g.cs", StringComparison.Ordinal)).GetText().ToString();
        Assert.Contains("private readonly ulong _bits;", compactCode, StringComparison.Ordinal);
        Assert.DoesNotContain("LayoutKind.Explicit", compactCode, StringComparison.Ordinal);

        string wideCode = Assert.Single(result.RunResult.GeneratedTrees, t => t.FilePath.EndsWith("UnityTest.WideUnityUnion.g.cs", StringComparison.Ordinal)).GetText().ToString();
        Assert.Contains("private readonly ulong _bits0;", wideCode, StringComparison.Ordinal);
        Assert.Contains("private readonly ulong _bits1;", wideCode, StringComparison.Ordinal);
        Assert.DoesNotContain("LayoutKind.Explicit", wideCode, StringComparison.Ordinal);
        // 12-byte Vector3/float3 must never use Unsafe.BitCast
        Assert.DoesNotContain("BitCast<global::UnityEngine.Vector3", wideCode, StringComparison.Ordinal);
        Assert.DoesNotContain("BitCast<Bits128, global::UnityEngine.Vector3", wideCode, StringComparison.Ordinal);
        Assert.DoesNotContain("BitCast<global::Unity.Mathematics.float3", wideCode, StringComparison.Ordinal);
    }

    private static (GeneratorDriverRunResult RunResult, System.Collections.Immutable.ImmutableArray<Diagnostic> GeneratorDiagnostics, System.Collections.Immutable.ImmutableArray<Diagnostic> CompilationDiagnostics)
        RunClassicWithDiagnostics(string source)
    {
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.CSharp9));
        CSharpCompilation compilation = SnapshotHelper.CreateClassicCompilation(new[] { syntaxTree });

        var generator = new ValueUnionGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator.AsSourceGenerator() },
            parseOptions: new CSharpParseOptions(LanguageVersion.CSharp9));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out var generatorDiagnostics);
        return (driver.GetRunResult(), generatorDiagnostics, outputCompilation.GetDiagnostics());
    }
}
