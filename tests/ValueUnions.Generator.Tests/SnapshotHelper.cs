using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

// Simple approved-files comparison: zero extra NuGet dependencies and deterministic normalized text diffs.
internal static class SnapshotHelper
{
    public static GeneratorDriverRunResult RunGenerator(string source, LanguageVersion languageVersion = LanguageVersion.Preview)
    {
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(languageVersion));
        CSharpCompilation compilation = CreateCompilation(new[] { syntaxTree }, languageVersion);

        var generator = new ValueUnionGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator.AsSourceGenerator() },
            parseOptions: new CSharpParseOptions(languageVersion));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);

        Assert.Empty(diagnostics);
        Assert.Empty(outputCompilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));

        return driver.GetRunResult();
    }

    public static CSharpCompilation CreateCompilation(IEnumerable<SyntaxTree> syntaxTrees, LanguageVersion languageVersion = LanguageVersion.Preview)
    {
        string? tpa = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
        Assert.False(string.IsNullOrWhiteSpace(tpa));

        MetadataReference[] references = tpa!
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToArray();

        return CSharpCompilation.Create(
            assemblyName: "GeneratorTestAssembly",
            syntaxTrees: syntaxTrees,
            references: references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    public static void AssertMatchesApproved(string actualSource, string approvedFileName)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Snapshots", approvedFileName);
        Assert.True(File.Exists(path), $"Approved snapshot file not found: {path}");

        string expected = Normalize(File.ReadAllText(path));
        string actual = Normalize(actualSource);

        Assert.Equal(expected, actual);
    }

    private static string Normalize(string text) =>
        text.Replace("\r\n", "\n").TrimEnd('\n', '\r');
}
