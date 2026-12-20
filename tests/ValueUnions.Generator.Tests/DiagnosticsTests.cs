using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

public class DiagnosticsTests
{
    [Theory]
    [InlineData("public partial struct NotReadOnly;")]
    [InlineData("public readonly struct NotPartial { }")]
    [InlineData("public readonly partial struct GenericUnion<T>;")]
    [InlineData("public readonly ref partial struct RefStructUnion;")]
    [InlineData("public readonly partial record struct PositionalRecordUnion(int X);")]
    [InlineData("public partial record struct NotReadOnlyRecord;")]
    [InlineData("public partial record RecordClassUnion;")]
    public void VU001_InvalidTargetStruct_ReportsError(string declaration)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion(typeof(int), typeof(bool))]
            {{declaration}}
            """;

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU001");
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
        Assert.EndsWith("#vu001", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
    }

    [Fact]
    public void VU001_NestedStruct_ReportsError()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace DiagTest;

            public static class Outer
            {
                [ValueUnion(typeof(int), typeof(bool))]
                public readonly partial struct NestedUnion;
            }
            """;

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU001");
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
    }

    [Fact]
    public void VU001_ValidReadonlyPartialStruct_DoesNotReportVU001()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion(typeof(int), typeof(bool))]
            public readonly partial struct ValidUnion;
            """;

        var (_, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.Empty(diagnostics);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void VU001_ValidReadonlyPartialRecordStruct_EmitsRecordStructWithoutSynthesizedMembers()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion(typeof(int), typeof(bool))]
            public readonly partial record struct ValidRecordUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.Empty(diagnostics);
        Assert.Empty(compDiagnostics.Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.ValidRecordUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();
        Assert.Contains("public readonly partial record struct ValidRecordUnion", code, StringComparison.Ordinal);
        Assert.DoesNotContain("public override bool Equals(object? obj)", code, StringComparison.Ordinal);
        Assert.DoesNotContain("operator ==", code, StringComparison.Ordinal);
        Assert.DoesNotContain("operator !=", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("typeof(int), typeof(int)")]
    [InlineData("typeof(int), typeof(System.Int32)")]
    [InlineData("typeof(string), typeof(int), typeof(string)")]
    public void VU002_DuplicateCaseTypes_ReportsError(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion({{caseTypes}})]
            public readonly partial struct DupUnion;
            """;

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU002");
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
        Assert.EndsWith("#vu002", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("typeof(ManagedBox)", "managed structs")]
    [InlineData("typeof(int?)", "Nullable<T>")]
    [InlineData("typeof(nint*)", "pointer")]
    [InlineData("typeof(System.ReadOnlySpan<byte>)", "ref structs")]
    [InlineData("typeof(System.Collections.Generic.List<>)", "unbound generic")]
    [InlineData("typeof(int*)", "pointer")]
    public void VU003_UnsupportedCaseType_ReportsErrorWithReason(string unsupportedType, string expectedReasonFragment)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            public struct ManagedBox
            {
                public string Label;
            }

            [ValueUnion(typeof(int), {{unsupportedType}})]
            public readonly partial struct BadUnion;
            """;

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source, allowUnsafe: true);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU003");
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
        Assert.Contains(expectedReasonFragment, diag.GetMessage(), StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("#vu003", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
    }

    [Fact]
    public void VU003_Exceeding254Cases_ReportsError()
    {
        var sb = new StringBuilder();
        sb.AppendLine("using AnAspect.ValueUnions;");
        sb.AppendLine("namespace DiagTest;");
        for (int i = 0; i < 255; i++)
        {
            sb.Append("public sealed class C").Append(i).AppendLine(" { }");
        }

        sb.Append("[ValueUnion(");
        for (int i = 0; i < 255; i++)
        {
            if (i > 0)
            {
                sb.Append(", ");
            }
            sb.Append("typeof(C").Append(i).Append(')');
        }
        sb.AppendLine(")]");
        sb.AppendLine("public readonly partial struct TooManyCases;");

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(sb.ToString());
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU003");
        Assert.Equal(DiagnosticSeverity.Error, diag.Severity);
        Assert.Contains("254", diag.GetMessage(), StringComparison.Ordinal);
    }

    [Fact]
    public void VU004_AllReferenceCases_WarnsAndStillCompiles()
    {
        const string source = """
            using System;
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion(typeof(string), typeof(Uri))]
            public readonly partial struct RefOnlyUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU004");
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.EndsWith("#vu004", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.Contains(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.RefOnlyUnion.g.cs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("typeof(int), typeof(string)")]
    [InlineData("typeof(int), typeof(bool)")]
    public void VU004_MixedOrValueCases_DoesNotWarnVU004(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion({{caseTypes}})]
            public readonly partial struct NotRefOnly;
            """;

        var (_, diagnostics, _) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.DoesNotContain(diagnostics, d => d.Id == "VU004");
    }

    [Theory]
    [InlineData("")]
    [InlineData("typeof(int)")]
    [InlineData("typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong), typeof(float)")]
    public void VU005_FewerThanTwoOrMoreThanEightCases_WarnsAndStillCompiles(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion({{caseTypes}})]
            public readonly partial struct EdgeCountUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU005");
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.EndsWith("#vu005", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
        Assert.Contains(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.EdgeCountUnion.g.cs", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("typeof(int), typeof(bool)")]
    [InlineData("typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint), typeof(long), typeof(ulong)")]
    public void VU005_TwoToEightCases_DoesNotWarnVU005(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion({{caseTypes}})]
            public readonly partial struct GoodCountUnion;
            """;

        var (_, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.Empty(diagnostics);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
    }

    [Fact]
    public void VU006_Tier3CustomUnmanagedStruct_WarnsNamesTypeAndEmitsXmlDoc()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace DiagTest;

            public readonly struct CustomData
            {
                public readonly int A;
                public readonly long B;
            }

            [ValueUnion(typeof(CustomData), typeof(int))]
            public readonly partial struct Tier3WarnUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU006");
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.EndsWith("#vu006", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
        Assert.Contains("CustomData", diag.GetMessage(), StringComparison.Ordinal);
        Assert.Contains("LayoutKind.Explicit", diag.GetMessage(), StringComparison.Ordinal);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.Tier3WarnUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();
        Assert.Contains("/// <summary>", code, StringComparison.Ordinal);
        Assert.Contains("<c>CustomData</c>", code, StringComparison.Ordinal);
        Assert.Contains("LayoutKind.Explicit", code, StringComparison.Ordinal);
    }

    [Fact]
    public void VU006_Tier2Over8Bytes_WarnsNamesTypesAndEmitsXmlDoc()
    {
        const string source = """
            using System;
            using System.Numerics;
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion(typeof(Guid), typeof(Vector3), typeof(int))]
            public readonly partial struct Tier2WideWarnUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Diagnostic diag = Assert.Single(diagnostics, d => d.Id == "VU006");
        Assert.Equal(DiagnosticSeverity.Warning, diag.Severity);
        Assert.EndsWith("#vu006", diag.Descriptor.HelpLinkUri, StringComparison.Ordinal);
        Assert.Contains("Guid", diag.GetMessage(), StringComparison.Ordinal);
        Assert.Contains("Vector3", diag.GetMessage(), StringComparison.Ordinal);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.Tier2WideWarnUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();
        Assert.Contains("/// <summary>", code, StringComparison.Ordinal);
        Assert.Contains("<c>Guid</c>, <c>Vector3</c>", code, StringComparison.Ordinal);
        Assert.DoesNotContain("LayoutKind.Explicit", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("typeof(System.Guid), typeof(decimal)")]
    [InlineData("typeof(CustomData), typeof(int)")]
    public void VU006_SuppressPerformanceWarningsTrue_SuppressesDiagnosticAndXmlDoc(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            public readonly struct CustomData
            {
                public readonly int Value;
            }

            [ValueUnion({{caseTypes}}, SuppressPerformanceWarnings = true)]
            public readonly partial struct SuppressedUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.DoesNotContain(diagnostics, d => d.Id == "VU006");
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.SuppressedUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();
        Assert.DoesNotContain("/// <summary>", code, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("typeof(int), typeof(long), typeof(double)")]
    [InlineData("typeof(System.DateTime), typeof(System.TimeSpan), typeof(System.DateOnly), typeof(System.Numerics.Vector2)")]
    public void VU006_Tier1AndTier2UpTo8Bytes_DoesNotWarnVU006(string caseTypes)
    {
        string source = $$"""
            using AnAspect.ValueUnions;

            namespace DiagTest;

            [ValueUnion({{caseTypes}})]
            public readonly partial struct CompactUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        Assert.Empty(diagnostics);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        SyntaxTree generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("DiagTest.CompactUnion.g.cs", StringComparison.Ordinal));
        string code = generated.GetText().ToString();
        Assert.DoesNotContain("/// <summary>", code, StringComparison.Ordinal);
        Assert.DoesNotContain("LayoutKind.Explicit", code, StringComparison.Ordinal);
    }
}
