using System.Collections.Immutable;
using AnAspect.ValueUnions.Classic;
using AnAspect.ValueUnions.Generated;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

/// <summary>
/// Generic case types via typeof (C# 9 / Unity-safe) and the C# 11+ generic attribute form.
/// </summary>
public class GenericCaseTypeTests
{
    private const string GenericAttribute2 = "AnAspect.ValueUnions.ValueUnionAttribute`2";
    private const string GenericAttribute3 = "AnAspect.ValueUnions.ValueUnionAttribute`3";
    private const string GenericAttribute4 = "AnAspect.ValueUnions.ValueUnionAttribute`4";

    // ---------------------------------------------------------------------------------------------
    // typeof(...) form with generic types (works on every LangVersion, including Unity C# 9)
    // ---------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("typeof(List<int>)", "global::System.Collections.Generic.List<int>")]
    [InlineData("typeof(Dictionary<string, int>)", "global::System.Collections.Generic.Dictionary<string, int>")]
    [InlineData("typeof(Dictionary<string, List<int?>>)", "global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.List<int?>>")]
    [InlineData("typeof(List<KeyValuePair<string, int[]>>)", "global::System.Collections.Generic.List<global::System.Collections.Generic.KeyValuePair<string, int[]>>")]
    [InlineData("typeof(int[])", "int[]")]
    [InlineData("typeof(int[][])", "int[][]")]
    [InlineData("typeof(string[,])", "string[,]")]
    [InlineData("typeof(List<int>[])", "global::System.Collections.Generic.List<int>[]")]
    [InlineData("typeof(KeyValuePair<int, long>)", "global::System.Collections.Generic.KeyValuePair<int, long>")]
    public void TypeofForm_GenericAndArrayCaseTypes_EmitFullyQualifiedNamesAndCompile(string caseType, string expectedTypeName)
    {
        foreach (bool classic in new[] { false, true })
        {
            string code = GenerateAndAssertCompiles(
                $"[ValueUnion({caseType}, typeof(long), SuppressPerformanceWarnings = true)]",
                classic ? LanguageVersion.CSharp9 : LanguageVersion.Preview,
                classic);

            Assert.Contains($"public GenericCases({expectedTypeName} value)", code, StringComparison.Ordinal);
            Assert.Contains($"out {expectedTypeName}", code, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void TypeofForm_SameGenericDefinitionWithDifferentArguments_GetsDistinctCases()
    {
        string code = GenerateAndAssertCompiles(
            "[ValueUnion(typeof(List<int>), typeof(List<string>), typeof(int))]",
            LanguageVersion.CSharp9,
            classic: true);

        Assert.Contains("global::System.Collections.Generic.List<int> value", code, StringComparison.Ordinal);
        Assert.Contains("global::System.Collections.Generic.List<string> value", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("typeof(System.Collections.Generic.List<>)")]
    [InlineData("typeof(System.Collections.Generic.Dictionary<,>)")]
    public void TypeofForm_UnboundGeneric_ReportsVU003(string caseType)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace GenericTest;

            [ValueUnion(typeof(int), {{caseType}})]
            public readonly partial struct Unbound;
            """;

        var (result, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU003");
        Assert.Contains("unbound generic", diag.GetMessage(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(result.GeneratedTrees, t => t.FilePath.EndsWith("GenericTest.Unbound.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void TypeofT_OnGenericUnion_IsRejectedByCompilerAndGenerator()
    {
        // C# forbids type parameters in attribute arguments (CS0416), so typeof(T) can never describe a case.
        const string source = """
            using AnAspect.ValueUnions;

            namespace GenericTest;

            [ValueUnion(typeof(T), typeof(long))]
            public readonly partial struct MyUnion<T>;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source, languageVersion: LanguageVersion.CSharp9);
        Assert.Contains(compDiagnostics, d => d.Id == "CS0416");
        Assert.Contains(diagnostics, d => d.Id == "VU001");
        Assert.DoesNotContain(result.GeneratedTrees, t => t.FilePath.EndsWith("GenericTest.MyUnion.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void ClassicSample_GenericCaseTypes_WorkAtRuntime()
    {
        var list = new List<int> { 1, 2, 3 };
        var dict = new Dictionary<string, List<int>> { ["a"] = list };
        int[] array = { 4, 5 };

        ClassicGenericCases fromList = list;
        ClassicGenericCases fromDict = dict;
        ClassicGenericCases fromArray = array;
        ClassicGenericCases fromLong = 42L;
        ClassicGenericCases fromNullList = new((List<int>)null!);

        Assert.True(fromList.TryGetValue(out List<int>? l) && ReferenceEquals(list, l));
        Assert.False(fromList.TryGetValue(out int[]? _));
        Assert.True(fromDict.TryGetValue(out Dictionary<string, List<int>>? d) && ReferenceEquals(dict, d));
        Assert.True(fromArray.TryGetValue(out int[]? a) && ReferenceEquals(array, a));
        Assert.True(fromLong.TryGetValue(out long v) && v == 42L);
        Assert.False(fromNullList.HasValue);
        Assert.Equal(new ClassicGenericCases(list), fromList);
        Assert.NotEqual(fromList, fromArray);
    }

    // ---------------------------------------------------------------------------------------------
    // Generic attribute form [ValueUnion<...>] (C# 11+, never compiled for Unity / C# 9)
    // ---------------------------------------------------------------------------------------------

    [Fact]
    public void GenericAttribute_IntLong_GeneratesSameUnionAsTypeofForm()
    {
        string generic = GenerateAndAssertCompiles("[ValueUnion<int, long>]", LanguageVersion.Preview, classic: false, symbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        string typeofForm = GenerateAndAssertCompiles("[ValueUnion(typeof(int), typeof(long))]", LanguageVersion.Preview, classic: false);

        Assert.Equal(typeofForm, generic);
    }

    [Theory]
    [InlineData("[ValueUnion<List<int>, Dictionary<string, int>, int>]", "global::System.Collections.Generic.Dictionary<string, int>")]
    [InlineData("[ValueUnion<int, string, double>]", "public GenericCases(double value)")]
    [InlineData("[ValueUnion<int[], List<int>[], Dictionary<string, List<int>>, long>]", "global::System.Collections.Generic.Dictionary<string, global::System.Collections.Generic.List<int>>")]
    [InlineData("[ValueUnion<System.Guid, decimal>(SuppressPerformanceWarnings = true)]", "public GenericCases(decimal value)")]
    public void GenericAttribute_Arity2To4_Compiles(string attribute, string expectedFragment)
    {
        string code = GenerateAndAssertCompiles(attribute, LanguageVersion.CSharp11, classic: false, symbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Contains(expectedFragment, code, StringComparison.Ordinal);
    }

    [Fact]
    public void GenericAttribute_Validations_MatchTypeofForm()
    {
        var (_, dup, _) = SnapshotHelper.RunGeneratorWithDiagnostics(
            WrapUnion("[ValueUnion<int, System.Int32>]"), preprocessorSymbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Single(dup, d => d.Id == "VU002");

        var (_, nullable, _) = SnapshotHelper.RunGeneratorWithDiagnostics(
            WrapUnion("[ValueUnion<int, int?>]"), preprocessorSymbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Single(nullable, d => d.Id == "VU003");

        var (_, perf, _) = SnapshotHelper.RunGeneratorWithDiagnostics(
            WrapUnion("[ValueUnion<System.Guid, int>]"), preprocessorSymbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Single(perf, d => d.Id == "VU006");
    }

    [Fact]
    public void GenericAttribute_TypeParameterArgument_IsRejectedByCompiler()
    {
        // C# forbids type parameters as attribute type arguments (CS8968).
        const string source = """
            using AnAspect.ValueUnions;

            namespace GenericTest;

            [ValueUnion<T, long>]
            public readonly partial struct MyUnion<T>;
            """;

        var (result, _, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source, preprocessorSymbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Contains(compDiagnostics, d => d.Id == "CS8968");
        Assert.DoesNotContain(result.GeneratedTrees, t => t.FilePath.EndsWith("GenericTest.MyUnion.g.cs", StringComparison.Ordinal));
    }

    [Fact]
    public void BothAttributeForms_OnSameStruct_ReportsSingleVU007AndDoesNotCrash()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace GenericTest;

            [ValueUnion(typeof(int), typeof(long))]
            [ValueUnion<int, long>]
            public readonly partial struct Twice;
            """;

        var (result, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source, preprocessorSymbols: ["VALUEUNIONS_GENERIC_ATTRIBUTES"]);
        Assert.Single(diagnostics, d => d.Id == "VU007");
        Assert.DoesNotContain(diagnostics, d => d.Id == "CS8785");
        Assert.All(result.Results, r => Assert.Null(r.Exception));
    }

    [Theory]
    [InlineData(LanguageVersion.CSharp11, new[] { "NET7_0_OR_GREATER" }, true)]
    [InlineData(LanguageVersion.Preview, new[] { "VALUEUNIONS_GENERIC_ATTRIBUTES" }, true)]
    [InlineData(LanguageVersion.Preview, new string[0], false)]
    [InlineData(LanguageVersion.CSharp9, new[] { "NET7_0_OR_GREATER", "UNITY_5_3_OR_NEWER" }, false)]
    [InlineData(LanguageVersion.CSharp9, new[] { "UNITY_2022_3_OR_NEWER", "UNITY_5_3_OR_NEWER", "NET_STANDARD_2_1" }, false)]
    [InlineData(LanguageVersion.CSharp11, new[] { "NET7_0_OR_GREATER", "VALUEUNIONS_DISABLE_GENERIC_ATTRIBUTES" }, false)]
    public void GenericAttributeClasses_AreOnlyCompiledWhenEnabled(LanguageVersion languageVersion, string[] symbols, bool expectGeneric)
    {
        var (_, diagnostics, output) = SnapshotHelper.RunGeneratorWithCompilation(
            WrapUnion("[ValueUnion(typeof(int), typeof(long))]"),
            languageVersion: languageVersion,
            preprocessorSymbols: symbols);

        Assert.Empty(diagnostics);
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        // Look only in the compiled assembly itself (referenced sample assemblies also contain internal copies).
        Assert.Equal(expectGeneric, output.Assembly.GetTypeByMetadataName(GenericAttribute2) is not null);
        Assert.Equal(expectGeneric, output.Assembly.GetTypeByMetadataName(GenericAttribute3) is not null);
        Assert.Equal(expectGeneric, output.Assembly.GetTypeByMetadataName(GenericAttribute4) is not null);
    }

    [Fact]
    public void UnityLikeClassicCompilation_DoesNotContainGenericAttributeClasses()
    {
        var (_, diagnostics, output) = SnapshotHelper.RunGeneratorWithCompilation(
            WrapUnion("[ValueUnion(typeof(System.Collections.Generic.List<int>), typeof(long))]"),
            languageVersion: LanguageVersion.CSharp9,
            preprocessorSymbols: ["UNITY_5_3_OR_NEWER", "NET_STANDARD_2_1"],
            classic: true);

        Assert.Empty(diagnostics);
        Assert.Empty(output.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning));
        Assert.Null(output.Assembly.GetTypeByMetadataName(GenericAttribute2));
        Assert.NotNull(output.Assembly.GetTypeByMetadataName("AnAspect.ValueUnions.ValueUnionAttribute"));
    }

    [Fact]
    public void Net11Sample_GenericAttributeUnions_WorkAtRuntime()
    {
        var i = new GenericIntOrLong(7);
        var l = new GenericIntOrLong(7L);
        Assert.True(i.TryGetValue(out int iv) && iv == 7);
        Assert.False(i.TryGetValue(out long _));
        Assert.True(l.TryGetValue(out long lv) && lv == 7L);
        Assert.NotEqual(i, l);

        var list = new List<int> { 1 };
        var c = new GenericCollectionCases(list);
        Assert.True(c.TryGetValue(out List<int>? extracted) && ReferenceEquals(list, extracted));
        Assert.False(c.TryGetValue(out int[]? _));
    }

    private static string WrapUnion(string attribute) => $$"""
        using System.Collections.Generic;
        using AnAspect.ValueUnions;

        namespace GenericTest
        {
            {{attribute}}
            public readonly partial struct GenericCases
            {
            }
        }
        """;

    private static string GenerateAndAssertCompiles(string attribute, LanguageVersion languageVersion, bool classic, string[]? symbols = null)
    {
        var (result, diagnostics, output) = SnapshotHelper.RunGeneratorWithCompilation(
            WrapUnion(attribute),
            languageVersion: languageVersion,
            preprocessorSymbols: symbols,
            classic: classic);

        Assert.Empty(diagnostics);
        ImmutableArray<Diagnostic> compDiagnostics = output.GetDiagnostics();
        Assert.Empty(compDiagnostics.Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("GenericTest.GenericCases.g.cs", StringComparison.Ordinal));
        return generated.GetText().ToString();
    }
}
