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

    [Fact]
    public void IncrementalGenerator_CachesHybridTier2AndTier3Unions()
    {
        SyntaxTree unionTree = CSharpSyntaxTree.ParseText("""
            using System;
            using System.Numerics;
            using AnAspect.ValueUnions;

            namespace Sample;

            public readonly struct CustomPair
            {
                public readonly int A;
                public readonly int B;
            }

            [ValueUnion(typeof(Guid), typeof(Vector3), typeof(int), SuppressPerformanceWarnings = true)]
            public readonly partial struct WideTier2Union;

            [ValueUnion(typeof(CustomPair), typeof(string), SuppressPerformanceWarnings = true)]
            public readonly partial struct Tier3Union;
            """, new CSharpParseOptions(LanguageVersion.Preview));

        SyntaxTree unrelatedTree = CSharpSyntaxTree.ParseText("""
            namespace Sample;

            public static class UnrelatedHelper
            {
                public static int Compute() => 1;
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

        driver = driver.RunGenerators(compilation1);
        GeneratorRunResult run1 = driver.GetRunResult().Results[0];
        var run1Outputs = run1.TrackedSteps["ExtractUnionModel"].SelectMany(s => s.Outputs).ToList();
        Assert.Equal(2, run1Outputs.Count);
        Assert.All(
            run1Outputs,
            output => Assert.Equal(IncrementalStepRunReason.New, output.Reason));

        SyntaxTree updatedUnrelatedTree = CSharpSyntaxTree.ParseText("""
            namespace Sample;

            public static class UnrelatedHelper
            {
                public static int Compute() => 999;
            }
            """, new CSharpParseOptions(LanguageVersion.Preview));

        CSharpCompilation compilation2 = compilation1.ReplaceSyntaxTree(unrelatedTree, updatedUnrelatedTree);
        driver = driver.RunGenerators(compilation2);
        GeneratorRunResult run2 = driver.GetRunResult().Results[0];

        Assert.All(
            run2.TrackedSteps["ExtractUnionModel"].SelectMany(s => s.Outputs),
            output => Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));

        Assert.All(
            run2.TrackedOutputSteps.Values.SelectMany(steps => steps).SelectMany(s => s.Outputs),
            output => Assert.True(output.Reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged));
    }
}
