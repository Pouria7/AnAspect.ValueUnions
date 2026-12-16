using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Toolchains;
using BenchmarkDotNet.Toolchains.CsProj;
using BenchmarkDotNet.Toolchains.DotNetCli;

namespace AnAspect.ValueUnions.Benchmarks;

public sealed class BenchmarkConfig : ManualConfig
{
    public BenchmarkConfig()
    {
        AddLogger(ConsoleLogger.Default);
        AddExporter(MarkdownExporter.GitHub);
        AddColumnProvider(DefaultColumnProviders.Instance);
        AddDiagnoser(new MemoryDiagnoser(new MemoryDiagnoserConfig(displayGenColumns: true)));

        // Short-circuit BenchmarkRunnerClean's pre-build RuntimeMoniker.GetRuntimeVersion() check,
        // which throws NotImplementedException for RuntimeMoniker.NotRecognized in BDN 0.15.8.
        WithOptions(ConfigOptions.DisableParallelBuild);

        AddJob(Job.Default
            .WithRuntime(CoreRuntime.CreateForNewVersion("net11.0", ".NET 11.0"))
            .WithToolchain(Net11OutOfProcessToolchain.Create())
            .WithWarmupCount(3)
            .WithIterationCount(8));
    }

    private sealed class Net11OutOfProcessToolchain : Toolchain
    {
        private Net11OutOfProcessToolchain(IToolchain inner)
            : base(inner.Name, inner.Generator, inner.Builder, inner.Executor)
        {
        }

        public static IToolchain Create() =>
            new Net11OutOfProcessToolchain(
                CsProjCoreToolchain.From(
                    new NetCoreAppSettings(
                        targetFrameworkMoniker: "net11.0",
                        runtimeFrameworkVersion: null!,
                        name: ".NET 11.0")));
    }
}

public static class BenchmarkData
{
    public const int Count = 1_000_000;

    public static readonly string[] StringPool =
    [
        "alpha", "beta", "gamma", "delta",
        "epsilon", "zeta", "eta", "theta",
    ];
}
