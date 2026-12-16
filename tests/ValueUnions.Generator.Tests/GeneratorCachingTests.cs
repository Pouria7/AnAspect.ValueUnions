using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

public class GeneratorCachingTests
{
    [Fact]
    public void IncrementalGenerator_CachesStepsOnUnchangedAndUnrelatedEdits()
    {
        SyntaxTree unionTree = CSharpSyntaxTree.ParseText("""
            using AnAspect.ValueUnions;

            namespace Sample;

            [ValueUnion(typeof(int), typeof(bool))]
            public readonly partial struct IntOrBool;
            """, new CSharpParseOptions(LanguageVersion.Preview));

        SyntaxTree unrelatedTree = CSharpSyntaxTree.ParseText("""
            namespace Sample;

            public static class Unrelated
            {
                public static int Value() => 1;
            }
            """, new CSharpParseOptions(LanguageVersion.Preview));

        CSharpCompilation compilation1 = SnapshotHelper.CreateCompilation(new[] { unionTree, unrelatedTree });

        var generator = new ValueUnionGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator.AsSourceGenerator() },
            parseOptions: new CSharpParseOptions(LanguageVersion.Preview),
            driverOptions: new GeneratorDriverOptions(
                disabledOutputs: IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));

        // First run: produces output
        driver = driver.RunGenerators(compilation1);
        GeneratorRunResult run1 = driver.GetRunResult().Results[0];
        Assert.Equal(IncrementalStepRunReason.New, run1.TrackedSteps["ExtractUnionModel"][0].Outputs[0].Reason);

        // Second run on identical compilation: must hit cache
        driver = driver.RunGenerators(compilation1);
        GeneratorRunResult run2 = driver.GetRunResult().Results[0];
        Assert.All(
            run2.TrackedSteps["ExtractUnionModel"].SelectMany(s => s.Outputs),
            output => Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));

        // Third run after editing an unrelated file: must hit cache and not regenerate
        SyntaxTree updatedUnrelatedTree = CSharpSyntaxTree.ParseText("""
            namespace Sample;

            public static class Unrelated
            {
                public static int Value() => 42;
            }
            """, new CSharpParseOptions(LanguageVersion.Preview));

        CSharpCompilation compilation2 = compilation1.ReplaceSyntaxTree(unrelatedTree, updatedUnrelatedTree);
        driver = driver.RunGenerators(compilation2);
        GeneratorRunResult run3 = driver.GetRunResult().Results[0];

        Assert.All(
            run3.TrackedSteps["ExtractUnionModel"].SelectMany(s => s.Outputs),
            output => Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));

        Assert.All(
            run3.TrackedOutputSteps.Values.SelectMany(steps => steps).SelectMany(s => s.Outputs),
            output => Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }
}
