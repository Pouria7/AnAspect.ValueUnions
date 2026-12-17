using BenchmarkDotNet.Running;

namespace AnAspect.ValueUnions.Benchmarks;

public static class Program
{
    public static void Main(string[] args)
    {
        if (args.Contains("--disasm", StringComparer.OrdinalIgnoreCase))
        {
            JitDisassembler.Run();
            return;
        }

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
