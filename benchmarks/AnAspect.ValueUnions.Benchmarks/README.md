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

---

## 3-Way Layout Comparison: `BitCast` (`_bits`) vs `LayoutKind.Explicit` vs Built-in `union`

Compares the three implementation strategies for both **Numeric (`int | bool | float`)** and **Vector3 (`int | bool | float | System.Numerics.Vector3`)** using the hand-written types in [`samples/HandWritten`](../../samples/HandWritten/HandWritten.csproj):

- **BitCast / `_bits`:** [`NumericValue`](../../samples/HandWritten/NumericValue.cs) and [`VectorValue`](../../samples/HandWritten/VectorValue.cs)
- **Explicit Layout (`[StructLayout(LayoutKind.Explicit)]` `Payload` with `[FieldOffset(0)]`):** [`ExplicitNumericValue`](../../samples/HandWritten/ExplicitNumericValue.cs) and [`ExplicitVectorValue`](../../samples/HandWritten/ExplicitVectorValue.cs)
- **Built-in C# 15 `union`:** [`BuiltinNumericValue` & `BuiltinVectorValue`](../../samples/HandWritten/BuiltinUnions.cs)

Suites in [`LayoutComparisonBenchmarks.cs`](LayoutComparisonBenchmarks.cs):

```powershell
# Run the 12 layout comparison benchmarks (BenchmarkDotNet)
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *Layout*

# Print Unsafe.SizeOf<T>() and Tier-1 RyuJIT x64 disassembly
$env:DOTNET_TieredCompilation="0"; dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --disasm
```

### 1. `Unsafe.SizeOf<T>()` & Memory Footprint

| Union Type | Strategy | `Unsafe.SizeOf<T>()` | `unmanaged` | Managed Heap Box (x64) |
|---|---|---:|:---:|---|
| `NumericValue` | `BitCast` (`uint _bits` + `byte _tag`) | **8 B** | Yes | **0 B** |
| `ExplicitNumericValue` | `LayoutKind.Explicit` (`Payload` + `byte _tag`) | **8 B** | Yes | **0 B** |
| `BuiltinNumericValue` | C# 15 `union` (`object? Value`) | **8 B** | No | 24 B per `int`/`bool`/`float` |
| `VectorValue` | `BitCast` (`uint _bits` + `_y` + `_z` + `byte _tag`) | **16 B** | Yes | **0 B** |
| `ExplicitVectorValue` | `LayoutKind.Explicit` (`Payload` + `byte _tag`) | **16 B** | Yes | **0 B** |
| `BuiltinVectorValue` | C# 15 `union` (`object? Value`) | **8 B** | No | 24 B (`int`/`bool`/`float`), 32 B (`Vector3`) |

### 2. Creation + Read (`LayoutCreateAndReadBenchmarks`, `1,000,000` Iterations)

| Method | Mean | Error | StdDev | Gen0 | Allocated | Relative vs `BitCast` |
|---|---:|---:|---:|---:|---:|---:|
| `Numeric_BitCast` | **1.950 ms** | 0.2797 ms | 0.1463 ms | - | **0 B** | **1.00x (fastest)** |
| `Numeric_Explicit` | 3.937 ms | 0.0861 ms | 0.0382 ms | - | **0 B** | 2.02x slower |
| `Numeric_Builtin` | 5.246 ms | 0.5057 ms | 0.2645 ms | 3820.3125 | 24,000,000 B | 2.69x slower |
| `Vector3_BitCast` | **2.930 ms** | 0.0946 ms | 0.0495 ms | - | **0 B** | **1.00x (fastest)** |
| `Vector3_Explicit` | 6.777 ms | 0.1438 ms | 0.0638 ms | - | **0 B** | 2.31x slower |
| `Vector3_Builtin` | 5.857 ms | 0.2527 ms | 0.1322 ms | 4140.6250 | 26,000,000 B | 2.00x slower |

### 3. Struct Copy + Non-Inlined ABI Pass (`LayoutStructCopyBenchmarks`, `1,000,000` Elements)

Reads pre-populated `T[1_000_000]` elements, copies each into a local, and passes it by value to `[MethodImpl(MethodImplOptions.NoInlining)] Consume(...)`:

| Method | Mean | Error | StdDev | Allocated | Relative vs `BitCast` |
|---|---:|---:|---:|---:|---:|
| `Numeric_BitCast_Copy` | 2.979 ms | 0.0649 ms | 0.0339 ms | **0 B** | 1.00x |
| `Numeric_Explicit_Copy` | **2.469 ms** | 0.0619 ms | 0.0275 ms | **0 B** | **1.21x faster** |
| `Numeric_Builtin_Copy` | 3.931 ms | 0.1286 ms | 0.0571 ms | **0 B** | 1.32x slower |
| `Vector3_BitCast_Copy` | 3.471 ms | 0.1088 ms | 0.0569 ms | **0 B** | 1.00x |
| `Vector3_Explicit_Copy` | **2.763 ms** | 0.0836 ms | 0.0437 ms | **0 B** | **1.26x faster** |
| `Vector3_Builtin_Copy` | 4.029 ms | 0.1095 ms | 0.0573 ms | **0 B** | 1.16x slower |

### 4. JIT Machine Code Quality (`DOTNET_TieredCompilation=0`, RyuJIT x86-64-v4)

| Method | Code Size | Instructions | Key RyuJIT Behavior |
|---|---:|---:|---|
| `Numeric_BitCast()` | **211 B** | 65 | Enregisters `_bits` (`ebx`) and `_tag` (`sil`) inside the loop — **0 stack spills** |
| `Numeric_Explicit()` | 220 B | 63 | Overlapping `[FieldOffset(0)]` disables struct promotion; zero-inits & spills `Payload` on the stack (`[rsp+8]`, `[rsp+10]`, `[rsp+18]`, `[rsp+20]`) every iteration |
| `Numeric_Builtin()` | 321 B | 81 | Calls `CORINFO_HELP_NEWSFAST` (24 B box) + sequential MethodTable pointer checks |
| `Vector3_BitCast()` | **333 B** | 87 | Enregisters all 4 fields (`ecx`, `xmm1`, `xmm2`, `edx`) — **0 stack spills** |
| `Vector3_Explicit()` | 393 B | 89 | Zero-inits stack `Payload`s (`[rsp+8/18/28]`, `[rsp+10/20/30]`) + store/reload via `[rsp+38]` / `vextractps [rsp+40]`, making it slower than `Vector3_Builtin` in tight creation loops |
| `Vector3_Builtin()` | 482 B | 102 | Calls `CORINFO_HELP_NEWSFAST` (24 B / 32 B boxes) + 4 MethodTable pointer checks |
| `Numeric_*_Copy()` (callers) | **69 B** | 22 | Identical 8 B register pass (`mov rcx, [rbx]`) across all 3 |
| `Vector3_BitCast_Copy()` / `Explicit_Copy()` (callers) | **81 B** | 24 | Identical 16 B SIMD copy (`vmovups xmm0, [rbx]; vmovups [rsp+20], xmm0; lea rcx, [rsp+20]`) |
| `Vector3_Builtin_Copy()` (caller) | **69 B** | 22 | Copies 8 B `object?` pointer (`mov rcx, [rbx]`) |
| `Consume(NumericValue)` | **107 B** | 33 | Unpacks `rcx` into `ebx` / `sil` registers |
| `Consume(ExplicitNumericValue)` | 121 B | 34 | Spills `rcx` to `[rsp+30]` and loads only the active case directly from `[rsp+30]` |
| `Consume(BuiltinNumericValue)` | 146 B | 38 | Null check + 3 MethodTable pointer comparisons + `[rbx+8]` dereference |
| `Consume(VectorValue)` | 195 B | 52 | Eagerly loads all 4 fields (`ebx`, `xmm6`, `xmm7`, `esi`), spilling/restoring `xmm6`/`xmm7` (`sub rsp, 48`) and re-packing `vinsertps` |
| `Consume(ExplicitVectorValue)` | **158 B** | 46 | Keeps `rbx = rcx`, checks `[rbx+0C]`, and reads only the active case from `[rbx]` (`vmovsd`/`vinsertps`/`vmovss`/`mov`) — **no `xmm6`/`xmm7` spill** (`sub rsp, 28`) |
| `Consume(BuiltinVectorValue)` | 203 B | 50 | Null check + 4 MethodTable pointer comparisons + heap dereference |

**Takeaway:**
- **Creation / tight loops (`BitCast` wins by 2.0–2.3x over `Explicit`, 2.0–2.7x over `Builtin`):** Non-overlapping fields (`_bits`, `_y`, `_z`, `_tag`) allow RyuJIT to promote the struct into scalar/XMM registers with zero stack traffic. `LayoutKind.Explicit` blocks struct promotion, forcing stack zero-initialization and store-to-load reloads on every construction.
- **Memory-backed read / non-inlined copy (`Explicit` wins by 1.21–1.26x over `BitCast`, 1.46–1.59x over `Builtin`):** Both 16 B structs emit identical `vmovups` caller copies (`81 B`), and both 8 B structs emit identical `mov rcx, [rbx]` (`69 B`), but inside `Consume(...)` the explicit layout avoids eagerly unpacking all fields into callee-saved `xmm6`/`xmm7` registers and instead reads only the matched `[FieldOffset(0)]` slice directly from the struct address.
