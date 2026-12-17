# AnAspect.ValueUnions
<p align="left">
  <img src="assets/icons/Fullsize.png" alt="AnAspect.ValueUnions" width="180" />
</p>

**Allocation-free custom union types for C# 15 / .NET 11 (and Classic C# 9 / Unity)**

[![NuGet](https://img.shields.io/nuget/v/AnAspect.ValueUnions.svg)](https://www.nuget.org/packages/AnAspect.ValueUnions)

> **Experimental (`v0.1.0`):** This project is currently experimental (`v0.1.0`) while the `v0.x` feature set settles—custom structs, generics, and Burst-friendly mode are not yet implemented.

A Roslyn incremental source generator (`IIncrementalGenerator`) and verified research repository for allocation-free discriminated union structs: native C# 15 `[Union]` / `IUnion` with zero-box pattern matching on `.NET 11`, and automatic Classic mode (`netstandard2.1` / C# 9 / Unity) with `implicit` operators, `Is*`, `TryGet*`, and `Match`.

> **Scope:** Incremental source generator (`src/ValueUnions.Generator`), hand-written golden references (`samples/HandWritten`), generated `.NET 11` and `netstandard2.1` / C# 9 samples (`samples/GeneratedNet11`, `samples/GeneratedClassic`), no `LayoutKind.Explicit`, xUnit verification, verified Release IL, and measured BenchmarkDotNet numbers.
>
> **Related project:** Looking for zero-discriminator, single-`object`-reference unions via IL weaving (optimal for reference types on pre-C# 15 runtimes)? See **[AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf)**.

---

## Quick Start: How to Use

Install the source generator from [NuGet](https://www.nuget.org/packages/AnAspect.ValueUnions):

```powershell
dotnet add package AnAspect.ValueUnions
```

Then annotate a top-level, non-generic `readonly partial struct` with `[ValueUnion(...)]`:

```csharp
using AnAspect.ValueUnions;

namespace MyApp;

[ValueUnion(typeof(int), typeof(bool), typeof(float))]
public readonly partial struct NumericValue;
```

The generator injects `internal sealed class ValueUnionAttribute` into your compilation via `RegisterPostInitializationOutput`, so there is **no runtime package dependency**—only the analyzer/generator reference (`DevelopmentDependency`).

### Repository Structure

- [`src/ValueUnions.Generator`](src/ValueUnions.Generator/ValueUnions.Generator.csproj): `netstandard2.0` Roslyn `IIncrementalGenerator` (`EnforceExtendedAnalyzerRules=true`).
- [`samples/HandWritten`](samples/HandWritten/HandWritten.csproj): Original hand-written `IntOrBool`, `NumericValue`, `IntOrString`, and `Builtin*` unions kept as the golden reference.
- [`samples/GeneratedNet11`](samples/GeneratedNet11/GeneratedNet11.csproj): Generated unions targeting `net11.0` (Union mode).
- [`samples/GeneratedClassic`](samples/GeneratedClassic/GeneratedClassic.csproj): Generated unions targeting `netstandard2.1` with `<LangVersion>9.0</LangVersion>` (Classic mode).
- [`samples/RealWorldScenario`](samples/RealWorldScenario/README.md): Real-world structured telemetry & metric-tag sample comparing `object?`, built-in C# 15 `union`, and `[ValueUnion]` (AI-generated).
- [`tests/ValueUnions.Generator.Tests`](tests/ValueUnions.Generator.Tests/ValueUnions.Generator.Tests.csproj): Shared hand-written vs. generated behavior tests, approved snapshot tests, diagnostic tests (`VU001`–`VU005`), and incremental caching tests.
- [`benchmarks/AnAspect.ValueUnions.Benchmarks`](benchmarks/AnAspect.ValueUnions.Benchmarks/README.md): BenchmarkDotNet suite (and full detailed tables) comparing the generated unions against built-in C# 15 `union` declarations.

---

## Two Output Modes (Detected Automatically)

`ValueUnionGenerator` detects the target mode from the `Compilation`—no MSBuild properties or user configuration required:

| Compilation capability | Union Mode (C# 15 / `.NET 11+`) | Classic Mode (C# 9–14 / `netstandard2.1` / Unity) |
|---|---|---|
| Detection | `System.Runtime.CompilerServices.UnionAttribute` exists in compilation | `UnionAttribute` is absent |
| Struct attributes & interfaces | `[Union]`, `IUnion`, `IEquatable<T>` | `IEquatable<T>` only (no `[Union]`, no `IUnion`) |
| Conversions | Constructors only (C# 15 provides implicit union conversions) | `public static implicit operator` per non-interface/`object` case |
| Pattern matching / access | `HasValue`, `Value`, `TryGetValue(out TCase)` | `HasValue`, `Value`, `TryGetValue(out TCase)`, `Is<Case>`, `TryGet<Case>`, `Match<TResult>`, `Match` (`Action`) |
| Float / `double` bit cast | `Unsafe.BitCast` (falls back to `BitConverter` or `unsafe` pointers if absent) | `Unsafe.BitCast` if available, else `BitConverter.SingleToInt32Bits` / `DoubleToInt64Bits`, else `unsafe` pointer helpers (requires `AllowUnsafeBlocks=true`) |
| Hashing | `HashCode.Combine` | `HashCode.Combine` if available, else `unchecked((_tag * 397) ^ ...)` |

---

## Supported Case Types (v0.1)

- **Payload tier (`uint _bits` if all value cases `<= 4` bytes, `ulong _bits` if any `8` bytes):**
  - `bool`, `char`
  - Unmanaged integer primitives: `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`
  - Floating-point primitives: `float`, `double`, `System.Half` (equality and hashing always go through `EqualityComparer<T>.Default`, never raw bits)
  - `enum` types (stored using their underlying integral type width)
- **Reference tier (adds one shared `object? _ref` field):**
  - `string` (compared via `StringComparison.Ordinal`)
  - Classes, interfaces, arrays, and delegates (compared via `EqualityComparer<T>.Default`)
  - Passing `null` to a reference-case constructor leaves `_tag == 0` (empty state), matching `default(T)`.
- **Limits:** Up to **254** cases (`byte _tag` reserves `0` for empty); `VU005` warns below `2` or above `8` cases.

---

## Unity / C# 9 (Classic Mode)

When `System.Runtime.CompilerServices.UnionAttribute` is not present (such as Unity on `netstandard2.1` with C# 9, or `.NET 8–10`), Classic mode emits C# 9-compatible code verified against `netstandard2.1` and `<LangVersion>9.0</LangVersion>`:

- Constructors for every case type (reference `null` leaves `_tag == 0`), `HasValue`, `Value`, `TryGetValue(out TCase)`, `IEquatable<T>`, `Equals`, `GetHashCode`, `==`, `!=`, and `ToString()`.
- `implicit operator` for every case except interfaces and `object` (C# forbids user-defined implicit conversions from interfaces/`object`).
- Per-case `Is<Case>` properties (e.g., `IsInt`, `IsBool`, `IsFloat`, `IsString`).
- Per-case `TryGet<Case>(out TCase value)` methods (omitting `[NotNullWhen(true)]` if the target lacks it).
- `TResult Match<TResult>(Func<T1, TResult> onCase1, ..., Func<TResult>? onEmpty = null)` and `void Match(Action<T1> onCase1, ..., Action? onEmpty = null)` (throws `InvalidOperationException` when empty and `onEmpty` is omitted).
- Uses `BitConverter.SingleToInt32Bits` / `DoubleToInt64Bits` on `netstandard2.1` (no `Unsafe.BitCast` required), and falls back to `HashCode.Combine` or unchecked XOR hashing when `System.HashCode` is unavailable.

---

## Diagnostics

| ID | Severity | Meaning |
|---|---|---|
| [`VU001`](#vu001) | Error | Target must be a top-level, non-generic `readonly partial struct` (not `ref struct`). |
| [`VU002`](#vu002) | Error | Duplicate case type in `[ValueUnion]`. |
| [`VU003`](#vu003) | Error | Case type is unsupported in v0.1 (or > 254 cases, or `float`/`double` bit-cast fallback needs `AllowUnsafeBlocks=true`). |
| [`VU004`](#vu004) | Warning | All cases are reference types — built-in C# 15 `union` (or a single `object?` wrapper) is already optimal. |
| [`VU005`](#vu005) | Warning | Fewer than 2 or more than 8 cases declared. |

<a id="vu001"></a>
- **VU001:** Ensure the annotated type is `readonly partial struct` at namespace/global scope with no generic type parameters and without `ref`.
<a id="vu002"></a>
- **VU002:** Remove duplicate `typeof(...)` entries (including type aliases such as `int` and `System.Int32`).
<a id="vu003"></a>
- **VU003:** v0.1 rejects custom structs, `decimal`, `nint`/`nuint`, `Nullable<T>`, `ref struct`, pointers, unbound generics (`List<>`), type parameters, `dynamic`, and `> 254` cases. On older targets lacking both `Unsafe.BitCast` and `BitConverter.SingleToInt32Bits`/`DoubleToInt64Bits`, enable `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`.
<a id="vu004"></a>
- **VU004:** Reference-only unions add an extra `_tag` byte and alignment padding (16 bytes vs. 8 bytes) without saving any boxing.
<a id="vu005"></a>
- **VU005:** Unions with `< 2` cases are usually plain structs/wrappers; unions with `> 8` cases often indicate a design that belongs in an interface hierarchy or tagged AST node.

---

## 1. The Problem: Boxing in C# 15 `union` Declarations

C# 15 introduces native union declarations:

```csharp
public union BuiltinNumericValue(int, bool, float);
```

Per the [C# 15 Union types reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union), a `union` declaration lowers to a `struct` implementing `System.Runtime.CompilerServices.IUnion` with a single `object? Value { get; }` auto-property and one constructor per case type. That keeps the struct compact (8 bytes on 64-bit), **but every value-type case (`int`, `bool`, `float`, structs) is boxed onto the managed heap on construction**, and every `switch` expression reads `Value` and performs `isinst` / `unbox.any`.

At the same time, C# 15 lets any custom `struct` or `class` decorated with `[Union]` opt into native union behaviors (implicit union conversions, exhaustive `switch` expressions, and enhanced nullability tracking). When that type also implements the [non-boxing access pattern](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union#non-boxing-access-pattern):

- `public bool HasValue { get; }`
- `public bool TryGetValue(out TCase value)` for each case type

the Roslyn compiler lowers `is` / `switch` pattern matching directly to `TryGetValue` calls and null checks to `HasValue` — **never touching `Value` or boxing in the hot path**.

### C# 15 / .NET 11 Implementation Notes

- **Runtime support:** Both `System.Runtime.CompilerServices.UnionAttribute` and `System.Runtime.CompilerServices.IUnion` ship in `.NET 11`, so no polyfills are needed when targeting `net11.0`.
- **Implicit conversions:** C# 15 provides implicit *union conversions* directly from each public single-parameter constructor (user-defined `implicit operator`s shadow union conversions and are unnecessary in C# 15).
- **`default(T)` invariant:** Following the [custom union types rules](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union#custom-union-types), our types reserve `_tag == 0` for the empty/default state so `default(T)` always has `HasValue == false` and `Value == null`, matching built-in `union` structs and keeping `HasValue`/`TryGetValue` consistent with `Value`.

---

## 2. The Design & Memory Layouts (No `LayoutKind.Explicit`)

Instead of an `object?` field, value-only unions store all payloads in a shared `uint _bits` (32-bit) field plus a 1-byte `_tag`, reinterpreting `float` bits via `Unsafe.BitCast<float, uint>` / `Unsafe.BitCast<uint, float>`. Mixed value + reference unions add one `object? _ref` field.

### `IntOrBool` (`int | bool`) — 8 bytes (`unmanaged`)

```text
Offset (bytes):   0   1   2   3   4   5   6   7
                +---+---+---+---+---+---+---+---+
                |     _bits     |tag|  padding  |
                +---+---+---+---+---+---+---+---+
                  uint (4 B)     1 B     3 B
```
- `_tag == 0`: empty (`default(IntOrBool)`, `HasValue == false`, `Value == null`)
- `_tag == 1`: `int` stored in `_bits` (`(int)_bits`)
- `_tag == 2`: `bool` stored in `_bits` (`0u` or `1u`)

### `NumericValue` (`int | bool | float`) — 8 bytes (`unmanaged`)

```text
Offset (bytes):   0   1   2   3   4   5   6   7
                +---+---+---+---+---+---+---+---+
                |     _bits     |tag|  padding  |
                +---+---+---+---+---+---+---+---+
                  uint (4 B)     1 B     3 B
```
- `_tag == 0`: empty (`default(NumericValue)`)
- `_tag == 1`: `int` in `_bits`
- `_tag == 2`: `bool` in `_bits`
- `_tag == 3`: IEEE-754 `float` bit-cast into `_bits` via `Unsafe.BitCast<float, uint>`

### `IntOrString` (`int | string`) — 16 bytes (64-bit, managed)

```text
Offset (bytes):   0   1   2   3   4   5   6   7   8   9  10  11  12  13  14  15
                +---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+
                |             _ref              |     _bits     |tag|  padding  |
                +---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+
                         object? (8 B)            uint (4 B)     1 B     3 B
```
- `_tag == 0`: empty (`default(IntOrString)` or `new IntOrString(null!)`)
- `_tag == 1`: `int` in `_bits` (`_ref == null`)
- `_tag == 2`: non-null `string` in `_ref` (`_bits == 0`)

### Built-in `Builtin*` (`public union Builtin*(...);`) — 8 bytes + heap box

```text
Stack / Array element (8 B):         Managed Heap (for every int / bool / float):
+-------------------------------+    +-----------------+-------------+---------+
|        object? Value          |--->| ObjectHeader/MT | boxed value | padding |  (24 B on x64)
+-------------------------------+    +-----------------+-------------+---------+
```

---

## 3. Verified IL Lowering (`ilspycmd -il`, Release)

Inspected `tests/AnAspect.ValueUnions.Tests/bin/Release/net11.0/AnAspect.ValueUnions.Tests.dll` and `src/AnAspect.ValueUnions/bin/Release/net11.0/AnAspect.ValueUnions.dll` compiled with `.NET SDK 11.0.101`:

### Custom `NumericValue` switch (`ConsumeCustomNumericValue`)

```il
IL_0000: ldarga.s 'value'
IL_0002: ldloca.s 4
IL_0004: call instance bool [AnAspect.ValueUnions]AnAspect.ValueUnions.NumericValue::TryGetValue(int32&)
IL_0009: stloc.s 5
IL_000b: ldloc.s 5
IL_000d: brfalse.s IL_0014
...
IL_0014: ldarga.s 'value'
IL_0016: ldloca.s 6
IL_0018: call instance bool [AnAspect.ValueUnions]AnAspect.ValueUnions.NumericValue::TryGetValue(bool&)
IL_001d: stloc.s 7
IL_001f: ldloc.s 7
IL_0021: brfalse.s IL_0028
...
IL_0028: ldarga.s 'value'
IL_002a: ldloca.s 8
IL_002c: call instance bool [AnAspect.ValueUnions]AnAspect.ValueUnions.NumericValue::TryGetValue(float32&)
IL_0031: stloc.s 9
IL_0033: ldloc.s 9
IL_0035: brfalse.s IL_0060
...
// Cold throw path only (if default(NumericValue) reaches an exhaustive switch without a null arm):
IL_0060: ldarg.0
IL_0061: box [AnAspect.ValueUnions]AnAspect.ValueUnions.NumericValue
IL_0066: call void '<PrivateImplementationDetails>'::ThrowSwitchExpressionException(object)
```

There is **zero `box`**, **zero `isinst`**, and **zero `unbox.any`** on the hot path — both in the caller and inside `TryGetValue` (`Unsafe.BitCast<uint, float>`). The only `box` instruction in the method sits on the cold `SwitchExpressionException` throw block.

### Built-in `BuiltinNumericValue` constructor & switch (`BuiltinNumericValue..ctor(float)` + `ConsumeBuiltinNumericValue`)

```il
// Constructor:
IL_0000: ldarg.0
IL_0001: ldarg.1
IL_0002: box [System.Runtime]System.Single
IL_0007: stfld object AnAspect.ValueUnions.BuiltinNumericValue::'<Value>k__BackingField'
IL_000c: ret

// Switch (ConsumeBuiltinNumericValue):
IL_0000: ldarga.s 'value'
IL_0002: call instance object [AnAspect.ValueUnions]AnAspect.ValueUnions.BuiltinNumericValue::get_Value()
IL_0007: stloc.s 4
IL_0009: ldloc.s 4
IL_000b: isinst [System.Runtime]System.Int32
IL_0010: brfalse.s IL_001c
IL_0012: ldloc.s 4
IL_0014: unbox.any [System.Runtime]System.Int32
...
IL_001c: ldloc.s 4
IL_001e: isinst [System.Runtime]System.Boolean
IL_0023: brfalse.s IL_002f
IL_0025: ldloc.s 4
IL_0027: unbox.any [System.Runtime]System.Boolean
...
IL_002f: ldloc.s 4
IL_0031: isinst [System.Runtime]System.Single
IL_0036: brfalse.s IL_0066
IL_0038: ldloc.s 4
IL_003a: unbox.any [System.Runtime]System.Single
```

---

## 4. Benchmark Results (Generated Unions, Release, .NET 11.0.1)

Measured with `BenchmarkDotNet v0.15.8` (out-of-process Release child builds targeting `net11.0`, `WarmupCount=3`, `IterationCount=8`) running the **source-generated** `IntOrBool`, `NumericValue`, and `IntOrString` structs from [`samples/GeneratedNet11`](samples/GeneratedNet11/GeneratedNet11.csproj) against the built-in C# 15 `Builtin*` declarations. See [`benchmarks/AnAspect.ValueUnions.Benchmarks/README.md`](benchmarks/AnAspect.ValueUnions.Benchmarks/README.md) for the full `Error` / `StdDev` / `Gen0–Gen2` breakdown.

- **OS / CPU:** Windows 11 (`10.0.26320.10270`), 11th Gen Intel Core i7-1165G7 @ 2.80GHz (4 physical / 8 logical cores)
- **SDK / Runtime:** `.NET SDK 11.0.101` / `.NET 11.0.1 (11.0.126.57004)`, `X64 RyuJIT x86-64-v4`, Concurrent Workstation GC

### (a) Creating + Switching `1,000,000` Values in a Tight Loop

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool` (`int \| bool`) | **1.012 ms** | 4.145 ms | **4.10x faster** | **0 B** | 24,000,000 B |
| `NumericValue` (`int \| bool \| float`) | **2.757 ms** | 7.308 ms | **2.65x faster** | **0 B** | 24,000,000 B |
| `IntOrString` (Mixed 50/50) | **1.640 ms** | 6.010 ms | **3.66x faster** | **0 B** | 12,000,000 B |
| `IntOrString` (StringsOnly) | 1.812 ms | **1.553 ms** | 0.86x (`Builtin` 1.17x) | 0 B | 0 B |

### (b) Allocating, Filling, and Summing a `T[1_000_000]` Array

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_Array` | **2.665 ms** | 69.243 ms | **25.98x faster** | **7.63 MB** | 30.52 MB |
| `NumericValue_Array` | **4.514 ms** | 66.402 ms | **14.71x faster** | **7.63 MB** | 30.52 MB |
| `IntOrString_Mixed_Array` | **6.962 ms** | 44.251 ms | **6.36x faster** | **15.26 MB** | 19.07 MB |
| `IntOrString_StringsOnly_Array` | 8.365 ms | **4.578 ms** | 0.55x (`Builtin` 1.83x) | 15.26 MB | **7.63 MB** |

### (c) Passing `1,000,000` Values Through a Non-Inlined Method (`MethodImplOptions.NoInlining`)

| Case | `ValueUnion` Mean | `BuiltinUnion` Mean | Speedup | `ValueUnion` Alloc | `BuiltinUnion` Alloc |
|---|---:|---:|---:|---:|---:|
| `IntOrBool_NoInline` | **3.513 ms** | 8.025 ms | **2.28x faster** | **0 B** | 24,000,000 B |
| `NumericValue_NoInline` | **4.465 ms** | 8.761 ms | **1.96x faster** | **0 B** | 24,000,000 B |
| `IntOrString_Mixed_NoInline` | **3.508 ms** | 5.362 ms | **1.53x faster** | **0 B** | 12,000,000 B |
| `IntOrString_StringsOnly_NoInline` | 4.026 ms | **3.402 ms** | 0.84x (`Builtin` 1.18x) | 0 B | 0 B |

---

## 5. Honest Analysis: When This Helps vs. When It Does Not

### Where custom value unions shine (beyond Unity)
1. **High-throughput expression evaluators, rule engines & tabular parsers (`int | long | double | bool | string`):**
   - Tight loops and `Span<T>` pipelines pass millions of scalar cells/tokens; keeping primitives inline eliminates all value-case heap allocations while sharing a single `_ref` slot for occasional strings.
2. **Columnar analytics / DataFrame / time-series buffers:**
   - Value-only unions (`IntOrBool`, `NumericValue`, `LongOrDouble`, enum + scalar) satisfy `where T : unmanaged`, work with `Span<T>` and `MemoryMarshal`, and avoid GC write barriers across million-element arrays (`7.63 MB` vs `30.52 MB` for 32-bit unions).
3. **Hot-path I/O & protocol state machines (`int | ParseError` or `long | IoStatus`):**
   - Returning scalar counts or error enums from per-frame/per-packet parsers avoids boxing while keeping C# 15 exhaustive `switch` checking.
4. **Multi-targeted libraries (`netstandard2.1` + `net11.0`):**
   - One `[ValueUnion(...)]` declaration emits native `[Union]` + zero-box pattern matching on `.NET 11` and `implicit` / `Is*` / `TryGet*` / `Match` on pre-C# 15 targets with zero runtime dependency.

### Where custom value unions do NOT win
1. **Reference-only workloads (`StringsOnly`):**
   - Neither union allocates boxes when storing `string`, so `BuiltinIntOrString` wins on every metric: **8 bytes vs 16 bytes** per element (`7.63 MB` vs `15.26 MB` array), **1.83x faster** on arrays (`4.578 ms` vs `8.365 ms`), **1.17x faster** in loops (`1.553 ms` vs `1.812 ms`), and **1.18x faster** across non-inlined calls (`3.402 ms` vs `4.026 ms`). That is why `VU004` warns when all cases are reference types—use the built-in `union` keyword (or [AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf) on pre-C# 15 runtimes).
2. **Non-inlined ABI boundary with 16-byte mixed structs (`ValueUnion_IntOrString_Mixed_NoInline`):**
   - Even with **0 B** allocated vs `12,000,000 B`, 16-byte structs exceed a single 64-bit register on the Windows x64 ABI (passed via stack/reference copy alongside tag checks and casts), whereas short-lived 24 B Gen0 boxes are cheap when none survive—so non-inlined margins (`3.508 ms` vs `5.362 ms`, **1.53x**) are narrower than tight loops (**3.66x**) or retained arrays (**6.36x**).
3. **Unions containing large structs:**
   - Sharing an unmanaged payload works well when cases are unmanaged primitives up to 8 bytes (`int`, `uint`, `float`, `double`, `bool`). If a union includes a 32- or 64-byte struct, copying the entire union by value on every assignment and method call can easily cost more than boxing.

---

## 6. Known Limitations

- **Distinct case types only:** C# 15 unions are *type unions*, not tagged discriminated unions with duplicate types (e.g., you cannot have two distinct `int` cases like `Meters(int)` vs `Seconds(int)` without wrapper structs).
- **Floating-point equality & hashing:** Raw bit equality fails for IEEE-754 floats (`+0.0f` and `-0.0f` have different bits `0x00000000` vs `0x80000000` yet are equal; distinct `NaN` payloads must hash identically if `Equals` uses `EqualityComparer<float>.Default`). `NumericValue` and generated floating-point unions explicitly delegate both `Equals` and `GetHashCode` to `EqualityComparer<T>.Default`.
- **Uninitialized padding bytes:** Each struct has trailing alignment padding that can hold arbitrary stack contents. Never compare or hash instances via raw memory (`memcmp`), and write `_tag` and `_bits` explicitly during binary serialization.
- **Struct size > 16 bytes & copy cost:** Larger structs spill out of registers and incur stack-copy overhead across non-inlined calls.
- **Non-atomic multi-field struct updates:** Unlike a single 8-byte `object?` reference assignment, a 16-byte `IntOrString` (`_ref` + `_bits` + `_tag`) cannot be written atomically without synchronization, so unsynchronized concurrent writes to a shared field can tear.

---

## 7. Not Yet Supported (v0.1)

- Custom structs as case types (arbitrary struct size / managed-field layout computation)
- Generic union declarations (`struct Result<T, TError>`) and unbound/type-parameter cases
- Burst-friendly mode (omitting `EqualityComparer<T>.Default` / `HashCode.Combine` in unmanaged-only unions)
- `LayoutKind.Explicit` / `[StructLayout]` packing
- `System.Text.Json` converters

---

## 8. Building, Testing, and Running Benchmarks

```powershell
# Build solution (warnings treated as errors)
dotnet build AnAspect.ValueUnions.sln -c Release

# Pack NuGet package (outputs src/ValueUnions.Generator/bin/Release/AnAspect.ValueUnions.0.1.0.nupkg)
dotnet pack src/ValueUnions.Generator/ValueUnions.Generator.csproj -c Release

# Run xUnit test suite (Debug and Release)
dotnet test AnAspect.ValueUnions.sln -c Debug
dotnet test AnAspect.ValueUnions.sln -c Release

# Run BenchmarkDotNet suite (Release required)
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *

# Inspect Release IL (requires ilspycmd)
ilspycmd -il tests/AnAspect.ValueUnions.Tests/bin/Release/net11.0/AnAspect.ValueUnions.Tests.dll -t AnAspect.ValueUnions.Tests.AllocationTests
```

*(Note: `BenchmarkDotNet 0.15.8` predates `RuntimeMoniker.Net11_0`, so [`BenchmarkConfig.cs`](benchmarks/AnAspect.ValueUnions.Benchmarks/BenchmarkConfig.cs) wraps `CsProjCoreToolchain` in a minimal `Net11OutOfProcessToolchain` that skips `DotNetSdkValidator.ValidateCoreSdks` while still compiling and running isolated out-of-process Release child binaries on `.NET 11.0`.)*

---

AI Generated — sample code, benchmark harness, and documentation were generated by AI and verified by compiling and running on .NET 11.0.1.

## License

MIT License — see [LICENSE](LICENSE).
