using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Iced.Intel;

namespace AnAspect.ValueUnions.Benchmarks;

internal static class JitDisassembler
{
    public static void Run()
    {
        Console.WriteLine("=== Unsafe.SizeOf<T>() ===");
        Console.WriteLine($"NumericValue:         {Unsafe.SizeOf<NumericValue>(),2} B (unmanaged: {IsUnmanaged<NumericValue>()})");
        Console.WriteLine($"ExplicitNumericValue: {Unsafe.SizeOf<ExplicitNumericValue>(),2} B (unmanaged: {IsUnmanaged<ExplicitNumericValue>()})");
        Console.WriteLine($"BuiltinNumericValue:  {Unsafe.SizeOf<BuiltinNumericValue>(),2} B (unmanaged: {IsUnmanaged<BuiltinNumericValue>()})");
        Console.WriteLine($"VectorValue:          {Unsafe.SizeOf<VectorValue>(),2} B (unmanaged: {IsUnmanaged<VectorValue>()})");
        Console.WriteLine($"ExplicitVectorValue:  {Unsafe.SizeOf<ExplicitVectorValue>(),2} B (unmanaged: {IsUnmanaged<ExplicitVectorValue>()})");
        Console.WriteLine($"BuiltinVectorValue:   {Unsafe.SizeOf<BuiltinVectorValue>(),2} B (unmanaged: {IsUnmanaged<BuiltinVectorValue>()})");
        Console.WriteLine();

        // Invoke all benchmark methods so RyuJIT compiles them (run with DOTNET_TieredCompilation=0 for Tier-1).
        var createBench = new LayoutCreateAndReadBenchmarks();
        _ = createBench.Numeric_BitCast();
        _ = createBench.Numeric_Explicit();
        _ = createBench.Numeric_Builtin();
        _ = createBench.Vector3_BitCast();
        _ = createBench.Vector3_Explicit();
        _ = createBench.Vector3_Builtin();

        var copyBench = new LayoutStructCopyBenchmarks();
        copyBench.Setup();
        _ = copyBench.Numeric_BitCast_Copy();
        _ = copyBench.Numeric_Explicit_Copy();
        _ = copyBench.Numeric_Builtin_Copy();
        _ = copyBench.Vector3_BitCast_Copy();
        _ = copyBench.Vector3_Explicit_Copy();
        _ = copyBench.Vector3_Builtin_Copy();

        var knownTargets = new Dictionary<ulong, string>();
        var entries = new List<(string TypeName, string DisplayName, ulong EntryIp)>();

        CollectMethods(typeof(LayoutCreateAndReadBenchmarks), entries, knownTargets);
        CollectMethods(typeof(LayoutStructCopyBenchmarks), entries, knownTargets);

        string? currentType = null;
        foreach (var (typeName, displayName, entryIp) in entries)
        {
            if (currentType != typeName)
            {
                currentType = typeName;
                Console.WriteLine("================================================================");
                Console.WriteLine($"TYPE: {typeName}");
                Console.WriteLine("================================================================");
            }

            DisassembleMethod(displayName, entryIp, knownTargets);
        }
    }

    private static bool IsUnmanaged<T>() => !RuntimeHelpers.IsReferenceOrContainsReferences<T>();

    private static void CollectMethods(
        Type type,
        List<(string TypeName, string DisplayName, ulong EntryIp)> entries,
        Dictionary<ulong, string> knownTargets)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                   BindingFlags.Instance | BindingFlags.Static |
                                   BindingFlags.DeclaredOnly;

        foreach (var method in type.GetMethods(flags))
        {
            string name = method.Name;
            if (!name.StartsWith("Numeric_", StringComparison.Ordinal) &&
                !name.StartsWith("Vector3_", StringComparison.Ordinal) &&
                name != "Consume")
            {
                continue;
            }

            RuntimeHelpers.PrepareMethod(method.MethodHandle);
            ulong rawIp = unchecked((ulong)method.MethodHandle.GetFunctionPointer().ToInt64());
            ulong entryIp = ResolveStub(rawIp);

            string paramList = string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name));
            string displayName = $"{method.Name}({paramList})";

            entries.Add((type.FullName ?? type.Name, displayName, entryIp));
            knownTargets.TryAdd(rawIp, $"{type.Name}.{displayName}");
            knownTargets.TryAdd(entryIp, $"{type.Name}.{displayName}");
        }
    }

    private static ulong ResolveStub(ulong ip)
    {
        byte[] buf = new byte[16];
        for (int hop = 0; hop < 4; hop++)
        {
            Marshal.Copy(unchecked((nint)ip), buf, 0, buf.Length);
            var reader = new ByteArrayCodeReader(buf);
            var decoder = Decoder.Create(64, reader, ip);
            decoder.Decode(out Instruction first);

            if (first.Mnemonic == Mnemonic.Jmp)
            {
                if (first.Op0Kind == OpKind.NearBranch64)
                {
                    ip = first.NearBranchTarget;
                    continue;
                }

                if (first.Op0Kind == OpKind.Memory && first.IsIPRelativeMemoryOperand)
                {
                    long target = Marshal.ReadInt64(unchecked((nint)first.IPRelativeMemoryAddress));
                    ip = unchecked((ulong)target);
                    continue;
                }
            }

            if (first.Mnemonic == Mnemonic.Mov &&
                first.Op0Kind == OpKind.Register && first.Op0Register == Register.RAX &&
                first.Op1Kind == OpKind.Immediate64 &&
                reader.CanReadByte)
            {
                decoder.Decode(out Instruction second);
                if (second.Mnemonic == Mnemonic.Jmp &&
                    second.Op0Kind == OpKind.Register && second.Op0Register == Register.RAX)
                {
                    ip = first.Immediate64;
                    continue;
                }
            }

            break;
        }

        return ip;
    }

    private static void DisassembleMethod(
        string displayName,
        ulong funcStart,
        Dictionary<ulong, string> knownTargets)
    {
        var formatter = new IntelFormatter(new FormatterOptions
        {
            FirstOperandCharIndex = 10,
        });
        var output = new StringOutput();
        var lines = new List<string>();
        byte[] buf = new byte[16];

        ulong curIp = funcStart;
        ulong maxTarget = funcStart;
        ulong endIp = funcStart;

        for (int i = 0; i < 250; i++)
        {
            Marshal.Copy(unchecked((nint)curIp), buf, 0, buf.Length);
            var reader = new ByteArrayCodeReader(buf);
            var decoder = Decoder.Create(64, reader, curIp);
            decoder.Decode(out Instruction instr);

            if (instr.IsInvalid || instr.Mnemonic == Mnemonic.Int3)
            {
                break;
            }

            if (instr.FlowControl is FlowControl.ConditionalBranch or FlowControl.UnconditionalBranch &&
                instr.Op0Kind is OpKind.NearBranch64 or OpKind.NearBranch32)
            {
                ulong branchTarget = instr.NearBranchTarget;
                if (branchTarget > curIp && branchTarget < funcStart + 4096 && branchTarget > maxTarget)
                {
                    maxTarget = branchTarget;
                }
            }

            formatter.Format(instr, output);
            string text = output.ToStringAndReset();

            string comment = string.Empty;
            if (instr.Mnemonic == Mnemonic.Call &&
                instr.Op0Kind is OpKind.NearBranch64 or OpKind.NearBranch32)
            {
                ulong callTarget = instr.NearBranchTarget;
                ulong resolvedCall = ResolveStub(callTarget);
                if (knownTargets.TryGetValue(callTarget, out string? targetName) ||
                    knownTargets.TryGetValue(resolvedCall, out targetName))
                {
                    comment = $" ; {targetName}";
                }
            }

            lines.Add($"  {curIp:X12}: {text}{comment}");
            endIp = instr.NextIP;

            if (instr.Mnemonic == Mnemonic.Ret && instr.NextIP > maxTarget)
            {
                break;
            }

            curIp = instr.NextIP;
        }

        Console.WriteLine($"--- {displayName} | Size: {endIp - funcStart} bytes | Instructions: {lines.Count} ---");
        foreach (string line in lines)
        {
            Console.WriteLine(line);
        }
        Console.WriteLine();
    }
}
