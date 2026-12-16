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
}
