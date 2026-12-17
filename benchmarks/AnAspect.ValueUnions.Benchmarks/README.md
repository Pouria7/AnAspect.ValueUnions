# AnAspect.ValueUnions Benchmarks

`BenchmarkDotNet` suite comparing the **source-generated** `[ValueUnion]` structs from [`samples/GeneratedNet11`](../../samples/GeneratedNet11/GeneratedNet11.csproj) (`AnAspect.ValueUnions.Generated.*`) against native C# 15 `public union` declarations (`Builtin*` in [`samples/HandWritten/BuiltinUnions.cs`](../../samples/HandWritten/BuiltinUnions.cs)).

---

## Benchmarks Included

1. **[`CreateAndSwitchBenchmarks`](CreateAndSwitchBenchmarks.cs)** — Creates and immediately switches over 1,000,000 Tier 1 / Reference union values in a tight loop.
2. **[`ArrayFillAndSumBenchmarks`](ArrayFillAndSumBenchmarks.cs)** — Allocates, fills, and sums a `T[1_000_000]` array, exposing backing-store size, write-barrier cost, and GC pressure.
3. **[`NonInlinedPassBenchmarks`](NonInlinedPassBenchmarks.cs)** — Passes 1,000,000 union values by value across `[MethodImpl(MethodImplOptions.NoInlining)]` boundaries, preventing JIT escape analysis from eliding boxes and exposing struct ABI copy cost.
4. **[`HybridCreateAndSwitchBenchmarks`](HybridLayoutBenchmarks.cs)** — Creates and switches over 1,000,000 Tier 2 (`Guid`, `decimal`) and Tier 3 (`CustomPoint2D`) union values vs. built-in `union`.
5. **[`HybridPassAndCopyBenchmarks`](HybridLayoutBenchmarks.cs)** — Traverses pre-populated `T[1_000_000]` arrays and passes Tier 2 (`Guid`, `decimal`) and Tier 3 (`CustomPoint2D`) unions across `[MethodImpl(MethodImplOptions.NoInlining)]` boundaries.
6. **[`LayoutComparisonBenchmarks`](LayoutComparisonBenchmarks.cs)** — 3-way comparison (`BitCast` vs. `LayoutKind.Explicit` vs. built-in `union`) for `NumericValue` and `VectorValue`, plus RyuJIT disassembly (`--disasm`).

---

## How to Run

Release configuration is required by BenchmarkDotNet:

```powershell
# Run all suites
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *

# Run a single suite
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *CreateAndSwitchBenchmarks*
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *ArrayFillAndSumBenchmarks*
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *NonInlinedPassBenchmarks*
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *Hybrid*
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
| `IntOrBool` (`int \| bool`) | **972.1 μs** | 4,222.7 μs | **4.34x faster** | **0 B** | 24,000,000 B |
| `NumericValue` (`int \| bool \| float`) | **1,910.3 μs** | 4,553.0 μs | **2.38x faster** | **0 B** | 24,000,000 B |
| `IntOrString` (Mixed 50/50) | **1,050.4 μs** | 3,653.1 μs | **3.48x faster** | **0 B** | 12,000,000 B |
| `IntOrString` (StringsOnly) | 1,226.0 μs | **986.2 μs** | 0.80x (`Builtin` 1.24x) | 0 B | 0 B |

<details>
<summary>Full BenchmarkDotNet table — CreateAndSwitchBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool` | 972.1 μs | 16.63 μs | 8.70 μs | - | - |
| `BuiltinUnion_IntOrBool` | 4,222.7 μs | 206.04 μs | 107.76 μs | 3820.3125 | 24000000 B |
| `ValueUnion_NumericValue` | 1,910.3 μs | 48.50 μs | 25.37 μs | - | - |
| `BuiltinUnion_NumericValue` | 4,553.0 μs | 161.82 μs | 71.85 μs | 3820.3125 | 24000000 B |
| `ValueUnion_IntOrString_Mixed` | 1,050.4 μs | 34.18 μs | 17.88 μs | - | - |
| `BuiltinUnion_IntOrString_Mixed` | 3,653.1 μs | 108.39 μs | 48.13 μs | 1910.1563 | 12000000 B |
| `ValueUnion_IntOrString_StringsOnly` | 1,226.0 μs | 51.42 μs | 26.89 μs | - | - |
| `BuiltinUnion_IntOrString_StringsOnly` | 986.2 μs | 21.89 μs | 9.72 μs | - | - |

</details>

---

### (b) Array Allocate + Fill + Sum (`T[1_000_000]`)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_Array` | **2.651 ms** | 71.556 ms | **26.99x faster** | **7.63 MB** | 30.52 MB |
| `NumericValue_Array` | **4.080 ms** | 69.238 ms | **16.97x faster** | **7.63 MB** | 30.52 MB |
| `IntOrString_Mixed_Array` | **7.559 ms** | 36.618 ms | **4.84x faster** | **15.26 MB** | 19.07 MB |
| `IntOrString_StringsOnly_Array` | 7.043 ms | **4.073 ms** | 0.58x (`Builtin` 1.73x) | 15.26 MB | **7.63 MB** |

<details>
<summary>Full BenchmarkDotNet table — ArrayFillAndSumBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Gen1 | Gen2 | Allocated |
|---|---:|---:|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool_Array` | 2.651 ms | 0.2914 ms | 0.1524 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |
| `BuiltinUnion_IntOrBool_Array` | 71.556 ms | 4.7204 ms | 2.0959 ms | 4875.0000 | 3250.0000 | 1125.0000 | 30.52 MB |
| `ValueUnion_NumericValue_Array` | 4.080 ms | 0.2589 ms | 0.1354 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |
| `BuiltinUnion_NumericValue_Array` | 69.238 ms | 6.2434 ms | 3.2654 ms | 4714.2857 | 3000.0000 | 1000.0000 | 30.52 MB |
| `ValueUnion_IntOrString_Mixed_Array` | 7.559 ms | 0.7788 ms | 0.4073 ms | 500.0000 | 500.0000 | 500.0000 | 15.26 MB |
| `BuiltinUnion_IntOrString_Mixed_Array` | 36.618 ms | 3.7477 ms | 1.9601 ms | 2750.0000 | 2000.0000 | 875.0000 | 19.07 MB |
| `ValueUnion_IntOrString_StringsOnly_Array` | 7.043 ms | 0.3890 ms | 0.2035 ms | 500.0000 | 500.0000 | 500.0000 | 15.26 MB |
| `BuiltinUnion_IntOrString_StringsOnly_Array` | 4.073 ms | 0.2565 ms | 0.1341 ms | 500.0000 | 500.0000 | 500.0000 | 7.63 MB |

</details>

---

### (c) Non-Inlined Pass (`1,000,000` Calls via `MethodImplOptions.NoInlining`)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_NoInline` | **2.740 ms** | 5.207 ms | **1.90x faster** | **0 B** | 24,000,000 B |
| `NumericValue_NoInline` | **3.209 ms** | 5.978 ms | **1.86x faster** | **0 B** | 24,000,000 B |
| `IntOrString_Mixed_NoInline` | **2.529 ms** | 3.535 ms | **1.40x faster** | **0 B** | 12,000,000 B |
| `IntOrString_StringsOnly_NoInline` | 2.849 ms | **2.219 ms** | 0.78x (`Builtin` 1.28x) | 0 B | 0 B |

<details>
<summary>Full BenchmarkDotNet table — NonInlinedPassBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `ValueUnion_IntOrBool_NoInline` | 2.740 ms | 0.1951 ms | 0.1020 ms | - | - |
| `BuiltinUnion_IntOrBool_NoInline` | 5.207 ms | 0.2066 ms | 0.1080 ms | 3820.3125 | 24000000 B |
| `ValueUnion_NumericValue_NoInline` | 3.209 ms | 0.0887 ms | 0.0464 ms | - | - |
| `BuiltinUnion_NumericValue_NoInline` | 5.978 ms | 0.1435 ms | 0.0751 ms | 3820.3125 | 24000000 B |
| `ValueUnion_IntOrString_Mixed_NoInline` | 2.529 ms | 0.0379 ms | 0.0198 ms | - | - |
| `BuiltinUnion_IntOrString_Mixed_NoInline` | 3.535 ms | 0.1123 ms | 0.0587 ms | 1910.1563 | 12000000 B |
| `ValueUnion_IntOrString_StringsOnly_NoInline` | 2.849 ms | 0.0834 ms | 0.0370 ms | - | - |
| `BuiltinUnion_IntOrString_StringsOnly_NoInline` | 2.219 ms | 0.0844 ms | 0.0441 ms | - | - |

</details>

---

### (d) Hybrid Layout Benchmarks (`Guid`, `decimal`, Custom Unmanaged Struct vs. Built-in `union`)

Tests v0.2.0 **Tier 2** (`GuidOrInt`, `DecimalOrInt` — 24 B, `_bits0`/`_bits1` via `Unsafe.BitCast`, no `LayoutKind.Explicit`) and **Tier 3** (`CustomPointOrInt` — 16 B, nested `LayoutKind.Explicit` `Payload` for `CustomPoint2D`).

#### Create + Switch (`HybridCreateAndSwitchBenchmarks`, `1,000,000` Iterations)

| Case | Tier | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---|---:|---:|---:|---:|---:|
| `GuidOrInt` (`Guid \| int`) | Tier 2 (16B) | **929.2 μs** | 3,995.8 μs | **4.30x faster** | **0 B** | 28,000,000 B |
| `DecimalOrInt` (`decimal \| int`) | Tier 2 (16B) | 16,357.4 μs | **11,158.4 μs** | 0.68x (`Builtin` 1.47x) | **0 B** | 32,000,000 B |
| `CustomStructOrInt` (`CustomPoint2D \| int`) | Tier 3 (Explicit) | **976.4 μs** | 4,907.4 μs | **5.03x faster** | **0 B** | 24,000,000 B |

#### Non-Inlined Array Pass (`HybridPassAndCopyBenchmarks`, `1,000,000` Elements)

| Case | Tier | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | Allocated |
|---|---|---:|---:|---:|---:|
| `GuidOrInt_Pass` | Tier 2 (16B) | **3.543 ms** | 5.840 ms | **1.65x faster** | **0 B** |
| `DecimalOrInt_Pass` | Tier 2 (16B) | 17.053 ms | **14.008 ms** | 0.82x (`Builtin` 1.22x) | **0 B** |
| `CustomStructOrInt_Pass` | Tier 3 (Explicit) | **2.364 ms** | 5.188 ms | **2.19x faster** | **0 B** |

*(Note: `DecimalOrInt` eliminates 32 MB of boxing, yet `decimal` arithmetic plus copying a 24-byte struct by value is slower than passing an 8-byte boxed reference when Gen0 boxes never survive—demonstrating why `VU006` warns on `>8B` value payloads.)*

<details>
<summary>Full BenchmarkDotNet tables — HybridCreateAndSwitchBenchmarks &amp; HybridPassAndCopyBenchmarks</summary>

| Method | Mean | Error | StdDev | Gen0 | Allocated |
|---|---:|---:|---:|---:|---:|
| `ValueUnion_GuidOrInt` | 929.2 μs | 17.49 μs | 7.77 μs | - | - |
| `BuiltinUnion_GuidOrInt` | 3,995.8 μs | 284.09 μs | 148.58 μs | 4460.9375 | 28000000 B |
| `ValueUnion_DecimalOrInt` | 16,357.4 μs | 661.87 μs | 236.03 μs | - | - |
| `BuiltinUnion_DecimalOrInt` | 11,158.4 μs | 740.91 μs | 387.51 μs | 5093.7500 | 32000000 B |
| `ValueUnion_CustomStructOrInt` | 976.4 μs | 13.55 μs | 6.02 μs | - | - |
| `BuiltinUnion_CustomStructOrInt` | 4,907.4 μs | 399.45 μs | 208.92 μs | 3820.3125 | 24000000 B |
| `ValueUnion_GuidOrInt_Pass` | 3.543 ms | 0.1096 ms | 0.0573 ms | - | - |
| `BuiltinUnion_GuidOrInt_Pass` | 5.840 ms | 0.2137 ms | 0.1118 ms | - | - |
| `ValueUnion_DecimalOrInt_Pass` | 17.053 ms | 0.8284 ms | 0.4333 ms | - | - |
| `BuiltinUnion_DecimalOrInt_Pass` | 14.008 ms | 1.1799 ms | 0.6171 ms | - | - |
| `ValueUnion_CustomStructOrInt_Pass` | 2.364 ms | 0.2300 ms | 0.1021 ms | - | - |
| `BuiltinUnion_CustomStructOrInt_Pass` | 5.188 ms | 0.5720 ms | 0.2992 ms | - | - |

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
