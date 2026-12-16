# AnAspect.ValueUnions Benchmarks

`BenchmarkDotNet` suite comparing the **source-generated** `[ValueUnion]` structs from [`samples/GeneratedNet11`](../../samples/GeneratedNet11/GeneratedNet11.csproj) (`AnAspect.ValueUnions.Generated.*`) against native C# 15 `public union` declarations (`BuiltinIntOrBool`, `BuiltinNumericValue`, `BuiltinIntOrString` in [`samples/HandWritten/BuiltinUnions.cs`](../../samples/HandWritten/BuiltinUnions.cs)).

---

## Benchmarks Included

1. **[`CreateAndSwitchBenchmarks`](CreateAndSwitchBenchmarks.cs)** — Creates and immediately switches over 1,000,000 union values in a tight loop.
2. **[`ArrayFillAndSumBenchmarks`](ArrayFillAndSumBenchmarks.cs)** — Allocates, fills, and sums a `T[1_000_000]` array, exposing backing-store size, write-barrier cost, and GC pressure.
3. **[`NonInlinedPassBenchmarks`](NonInlinedPassBenchmarks.cs)** — Passes 1,000,000 union values by value across `[MethodImpl(MethodImplOptions.NoInlining)]` boundaries, preventing JIT escape analysis from eliding boxes and exposing struct ABI copy cost.

---

## How to Run

Release configuration is required by BenchmarkDotNet:

```powershell
# Run all 24 benchmarks
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *

# Run a single suite
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *CreateAndSwitchBenchmarks*
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *ArrayFillAndSumBenchmarks*
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *NonInlinedPassBenchmarks*
```

*(Note: `BenchmarkDotNet 0.15.8` predates `RuntimeMoniker.Net11_0`, so [`BenchmarkConfig.cs`](BenchmarkConfig.cs) wraps `CsProjCoreToolchain` in `Net11OutOfProcessToolchain` to compile and run isolated out-of-process Release child binaries on `.NET 11.0` with `WarmupCount=3`, `IterationCount=8`, and `MemoryDiagnoser`.)*

---

## Measured Environment

- **Tooling:** `BenchmarkDotNet v0.15.8`
- **OS:** Windows 11 (`10.0.26320.10270`)
- **CPU:** 11th Gen Intel Core i7-1165G7 @ 2.80GHz (1 CPU, 4 physical / 8 logical cores)
- **SDK / Runtime:** `.NET SDK 11.0.101` / `.NET 11.0.1 (11.0.126.57004)`, `X64 RyuJIT x86-64-v4`, Concurrent Workstation GC

---

## Results

### (a) Create + Switch (`1,000,000` Values in a Tight Loop)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool` (`int \| bool`) | **1.012 ms** | 4.145 ms | **4.10x faster** | **0 B** | 24,000,000 B |
| `NumericValue` (`int \| bool \| float`) | **2.757 ms** | 7.308 ms | **2.65x faster** | **0 B** | 24,000,000 B |
| `IntOrString` (Mixed 50/50) | **1.640 ms** | 6.010 ms | **3.66x faster** | **0 B** | 12,000,000 B |
| `IntOrString` (StringsOnly) | 1.812 ms | **1.553 ms** | 0.86x (`Builtin` 1.17x) | 0 B | 0 B |

<details>
<summary>Full BenchmarkDotNet table — CreateAndSwitchBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool` | 1.012 ms | 0.1137 ms | 0.0505 ms | - | - |
| `BuiltinUnion_IntOrBool` | 4.145 ms | 0.4077 ms | 0.2133 ms | 3820.3125 | 24000000 B |
| `ValueUnion_NumericValue` | 2.757 ms | 0.3213 ms | 0.1680 ms | - | - |
| `BuiltinUnion_NumericValue` | 7.308 ms | 0.7291 ms | 0.3813 ms | 3812.5000 | 24000000 B |
| `ValueUnion_IntOrString_Mixed` | 1.640 ms | 0.0763 ms | 0.0339 ms | - | - |
| `BuiltinUnion_IntOrString_Mixed` | 6.010 ms | 0.6677 ms | 0.3492 ms | 1906.2500 | 12000000 B |
| `ValueUnion_IntOrString_StringsOnly` | 1.812 ms | 0.0503 ms | 0.0223 ms | - | - |
| `BuiltinUnion_IntOrString_StringsOnly` | 1.553 ms | 0.1117 ms | 0.0584 ms | - | - |

</details>

---

### (b) Array Allocate + Fill + Sum (`T[1_000_000]`)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_Array` | **2.665 ms** | 69.243 ms | **25.98x faster** | **7.63 MB** | 30.52 MB |
| `NumericValue_Array` | **4.514 ms** | 66.402 ms | **14.71x faster** | **7.63 MB** | 30.52 MB |
| `IntOrString_Mixed_Array` | **6.962 ms** | 44.251 ms | **6.36x faster** | **15.26 MB** | 19.07 MB |
| `IntOrString_StringsOnly_Array` | 8.365 ms | **4.578 ms** | 0.55x (`Builtin` 1.83x) | 15.26 MB | **7.63 MB** |

<details>
<summary>Full BenchmarkDotNet table — ArrayFillAndSumBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Gen1 | Gen2 | Allocated |
|---|---:|---:|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool_Array` | 2.665 ms | 0.1646 ms | 0.0731 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |
| `BuiltinUnion_IntOrBool_Array` | 69.243 ms | 3.5943 ms | 1.8799 ms | 4875.0000 | 3250.0000 | 1125.0000 | 30.52 MB |
| `ValueUnion_NumericValue_Array` | 4.514 ms | 0.6935 ms | 0.3627 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |
| `BuiltinUnion_NumericValue_Array` | 66.402 ms | 6.1416 ms | 3.2122 ms | 4714.2857 | 3000.0000 | 1000.0000 | 30.52 MB |
| `ValueUnion_IntOrString_Mixed_Array` | 6.962 ms | 0.8489 ms | 0.4440 ms | 500.0000 | 500.0000 | 500.0000 | 15.26 MB |
| `BuiltinUnion_IntOrString_Mixed_Array` | 44.251 ms | 6.7660 ms | 3.5387 ms | 2700.0000 | 1800.0000 | 800.0000 | 19.07 MB |
| `ValueUnion_IntOrString_StringsOnly_Array` | 8.365 ms | 2.3823 ms | 1.2460 ms | 500.0000 | 500.0000 | 500.0000 | 15.26 MB |
| `BuiltinUnion_IntOrString_StringsOnly_Array` | 4.578 ms | 0.4050 ms | 0.2118 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |

</details>

---

### (c) Non-Inlined Pass (`1,000,000` Calls via `MethodImplOptions.NoInlining`)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_NoInline` | **3.513 ms** | 8.025 ms | **2.28x faster** | **0 B** | 24,000,000 B |
| `NumericValue_NoInline` | **4.465 ms** | 8.761 ms | **1.96x faster** | **0 B** | 24,000,000 B |
| `IntOrString_Mixed_NoInline` | **3.508 ms** | 5.362 ms | **1.53x faster** | **0 B** | 12,000,000 B |
| `IntOrString_StringsOnly_NoInline` | 4.026 ms | **3.402 ms** | 0.84x (`Builtin` 1.18x) | 0 B | 0 B |

<details>
<summary>Full BenchmarkDotNet table — NonInlinedPassBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool_NoInline` | 3.513 ms | 0.1021 ms | 0.0453 ms | - | - |
| `BuiltinUnion_IntOrBool_NoInline` | 8.025 ms | 0.0758 ms | 0.0270 ms | 3820.3125 | 24000000 B |
| `ValueUnion_NumericValue_NoInline` | 4.465 ms | 0.2718 ms | 0.1421 ms | - | - |
| `BuiltinUnion_NumericValue_NoInline` | 8.761 ms | 0.9195 ms | 0.4083 ms | 3812.5000 | 24000000 B |
| `ValueUnion_IntOrString_Mixed_NoInline` | 3.508 ms | 0.1901 ms | 0.0844 ms | - | - |
| `BuiltinUnion_IntOrString_Mixed_NoInline` | 5.362 ms | 0.3252 ms | 0.1701 ms | 1906.2500 | 12000000 B |
| `ValueUnion_IntOrString_StringsOnly_NoInline` | 4.026 ms | 0.3028 ms | 0.1344 ms | - | - |
| `BuiltinUnion_IntOrString_StringsOnly_NoInline` | 3.402 ms | 0.4660 ms | 0.2437 ms | - | - |

</details>
