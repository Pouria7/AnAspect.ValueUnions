using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ValueUnions.Generator.Tests;

// Simple approved-files comparison: zero extra NuGet dependencies and deterministic normalized text diffs.
internal static class SnapshotHelper
{
    public static GeneratorDriverRunResult RunGenerator(string source, LanguageVersion languageVersion = LanguageVersion.Preview)
    {
        var (runResult, generatorDiagnostics, compilationDiagnostics) = RunGeneratorWithDiagnostics(source, languageVersion: languageVersion);

        Assert.Empty(generatorDiagnostics);
        Assert.Empty(compilationDiagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));

        return runResult;
    }

    public static (GeneratorDriverRunResult RunResult, ImmutableArray<Diagnostic> GeneratorDiagnostics, ImmutableArray<Diagnostic> CompilationDiagnostics)
        RunGeneratorWithDiagnostics(
            string source,
            bool allowUnsafe = false,
            LanguageVersion languageVersion = LanguageVersion.Preview,
            string[]? preprocessorSymbols = null)
    {
        var (runResult, generatorDiagnostics, outputCompilation) =
            RunGeneratorWithCompilation(source, allowUnsafe, languageVersion, preprocessorSymbols);
        return (runResult, generatorDiagnostics, outputCompilation.GetDiagnostics());
    }

    public static (GeneratorDriverRunResult RunResult, ImmutableArray<Diagnostic> GeneratorDiagnostics, Compilation OutputCompilation)
        RunGeneratorWithCompilation(
            string source,
            bool allowUnsafe = false,
            LanguageVersion languageVersion = LanguageVersion.Preview,
            string[]? preprocessorSymbols = null,
            bool classic = false)
    {
        var parseOptions = new CSharpParseOptions(languageVersion, preprocessorSymbols: preprocessorSymbols);
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, parseOptions);
        CSharpCompilation compilation = classic
            ? CreateClassicCompilation(new[] { syntaxTree })
            : CreateCompilation(new[] { syntaxTree }, allowUnsafe);

        var generator = new ValueUnionGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator.AsSourceGenerator() },
            parseOptions: parseOptions);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> generatorDiagnostics);
        return (driver.GetRunResult(), generatorDiagnostics, outputCompilation);
    }

    public static GeneratorDriverRunResult RunClassicGenerator(string source, LanguageVersion languageVersion = LanguageVersion.CSharp9)
    {
        SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(languageVersion));
        CSharpCompilation compilation = CreateClassicCompilation(new[] { syntaxTree });

        var generator = new ValueUnionGenerator();
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
            generators: new[] { generator.AsSourceGenerator() },
            parseOptions: new CSharpParseOptions(languageVersion));

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out Compilation outputCompilation, out ImmutableArray<Diagnostic> diagnostics);

        Assert.Empty(diagnostics);
        Assert.Empty(outputCompilation.GetDiagnostics().Where(d => d.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning));

        return driver.GetRunResult();
    }

    public static CSharpCompilation CreateCompilation(IEnumerable<SyntaxTree> syntaxTrees, bool allowUnsafe = false)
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
            options: new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                allowUnsafe: allowUnsafe,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    public static CSharpCompilation CreateClassicCompilation(IEnumerable<SyntaxTree> syntaxTrees)
    {
        string netstandardPath = ResolveNetStandard21ReferencePath();

        return CSharpCompilation.Create(
            assemblyName: "GeneratorClassicTestAssembly",
            syntaxTrees: syntaxTrees,
            references: new MetadataReference[] { MetadataReference.CreateFromFile(netstandardPath) },
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static string ResolveNetStandard21ReferencePath()
    {
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string packsRoot = Path.Combine(programFiles, "dotnet", "packs", "NETStandard.Library.Ref");
        if (Directory.Exists(packsRoot))
        {
            string? found = Directory.GetFiles(packsRoot, "netstandard.dll", SearchOption.AllDirectories)
                .FirstOrDefault(p => p.Contains("netstandard2.1", StringComparison.OrdinalIgnoreCase));
            if (found is not null)
            {
                return found;
            }
        }

        throw new FileNotFoundException("Could not locate netstandard2.1 reference assembly under NETStandard.Library.Ref.");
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
