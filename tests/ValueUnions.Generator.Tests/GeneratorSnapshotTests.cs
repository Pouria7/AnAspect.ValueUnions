namespace ValueUnions.Generator.Tests;

public class GeneratorSnapshotTests
{
    [Fact]
    public void IntOrBool_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(int), typeof(bool))]
            public readonly partial struct IntOrBool;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.IntOrBool.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "IntOrBool.Net11.approved.cs");
    }

    [Fact]
    public void NumericValue_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(int), typeof(bool), typeof(float))]
            public readonly partial struct NumericValue;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.NumericValue.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "NumericValue.Net11.approved.cs");
    }

    [Fact]
    public void EnumUnion_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            public enum SampleStatus : byte
            {
                Unknown = 0,
                Ready = 1,
            }

            [ValueUnion(typeof(SampleStatus), typeof(int))]
            public readonly partial struct EnumUnion;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.EnumUnion.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "EnumUnion.Net11.approved.cs");
    }

    [Fact]
    public void LongOrDouble_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(long), typeof(double))]
            public readonly partial struct LongOrDouble;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.LongOrDouble.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "LongOrDouble.Net11.approved.cs");
    }

    [Fact]
    public void IntOrString_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(int), typeof(string))]
            public readonly partial struct IntOrString;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.IntOrString.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "IntOrString.Net11.approved.cs");
    }

    [Fact]
    public void StringOrUri_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using System;
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(string), typeof(Uri))]
            public readonly partial struct StringOrUri;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        var warning = Assert.Single(diagnostics);
        Assert.Equal("VU004", warning.Id);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error));
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.StringOrUri.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "StringOrUri.Net11.approved.cs");
    }

    [Fact]
    public void NumericValue_Classic_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample
            {
                [ValueUnion(typeof(int), typeof(bool), typeof(float))]
                public readonly partial struct NumericValue
                {
                }
            }
            """;

        var result = SnapshotHelper.RunClassicGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.NumericValue.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "NumericValue.Classic.approved.cs");
    }

    [Fact]
    public void DateOrInt_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using System;
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(DateTime), typeof(TimeSpan), typeof(int))]
            public readonly partial struct DateOrInt;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.DateOrInt.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "DateOrInt.Net11.approved.cs");
    }

    [Fact]
    public void GuidOrVector3_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using System;
            using System.Numerics;
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(Guid), typeof(Vector3), typeof(int))]
            public readonly partial struct GuidOrVector3;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        var warning = Assert.Single(diagnostics);
        Assert.Equal("VU006", warning.Id);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error));
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.GuidOrVector3.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "GuidOrVector3.Net11.approved.cs");
    }

    [Fact]
    public void CustomStructUnion_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            public readonly struct CustomPoint
            {
                public readonly int X;
                public readonly int Y;
            }

            [ValueUnion(typeof(CustomPoint), typeof(int), typeof(string))]
            public readonly partial struct CustomStructUnion;
            """;

        var (result, diagnostics, compDiagnostics) = SnapshotHelper.RunGeneratorWithDiagnostics(source);
        var warning = Assert.Single(diagnostics);
        Assert.Equal("VU006", warning.Id);
        Assert.Empty(compDiagnostics.Where(d => d.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error));
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.CustomStructUnion.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "CustomStructUnion.Net11.approved.cs");
    }

    [Fact]
    public void CustomStructUnion_Suppressed_Net11_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample;

            public readonly struct CustomPoint
            {
                public readonly int X;
                public readonly int Y;
            }

            [ValueUnion(typeof(CustomPoint), typeof(int), typeof(string), SuppressPerformanceWarnings = true)]
            public readonly partial struct CustomStructUnion;
            """;

        var result = SnapshotHelper.RunGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.CustomStructUnion.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "CustomStructUnion.Suppressed.Net11.approved.cs");
    }

    [Fact]
    public void GuidOrVector3_Classic_MatchesApprovedSnapshot()
    {
        const string source = """
            using System;
            using System.Numerics;
            using AnAspect.ValueUnions;

            namespace Sample
            {
                [ValueUnion(typeof(Guid), typeof(Vector3), typeof(int), SuppressPerformanceWarnings = true)]
                public readonly partial struct GuidOrVector3
                {
                }
            }
            """;

        var result = SnapshotHelper.RunClassicGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.GuidOrVector3.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "GuidOrVector3.Classic.approved.cs");
    }

    [Fact]
    public void CustomStructUnion_Classic_MatchesApprovedSnapshot()
    {
        const string source = """
            using AnAspect.ValueUnions;

            namespace Sample
            {
                public readonly struct CustomPoint
                {
                    public readonly int X;
                    public readonly int Y;
                }

                [ValueUnion(typeof(CustomPoint), typeof(int), typeof(string), SuppressPerformanceWarnings = true)]
                public readonly partial struct CustomStructUnion
                {
                }
            }
            """;

        var result = SnapshotHelper.RunClassicGenerator(source);
        var generated = Assert.Single(result.GeneratedTrees, t => t.FilePath.EndsWith("Sample.CustomStructUnion.g.cs", StringComparison.Ordinal));

        SnapshotHelper.AssertMatchesApproved(generated.GetText().ToString(), "CustomStructUnion.Classic.approved.cs");
    }
}
