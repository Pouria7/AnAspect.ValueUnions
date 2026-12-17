# AnAspect.ValueUnions

<p align="left">
  <img src="assets/icons/Fullsize.png" alt="AnAspect.ValueUnions" width="160" />
</p>

**Zero-allocation, zero-dependency discriminated union structs for C# 15 / .NET 11 and Classic C# 9 / `netstandard2.1` / Unity.**

[![NuGet](https://img.shields.io/nuget/v/AnAspect.ValueUnions.svg)](https://www.nuget.org/packages/AnAspect.ValueUnions)

> **Experimental (`v0.2.0`):** Supports primitives, enums, well-known `<=16B` structs (`DateTime`, `Guid`, `decimal`, `Vector3`, Unity types) without `LayoutKind.Explicit`, and arbitrary unmanaged structs via nested explicit `Payload`.  
> **Related project:** Looking for zero-discriminator, single-`object` reference unions via IL weaving on pre-C# 15 runtimes? See **[AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf)**.

---

## Quick Start

Install the source generator from [NuGet](https://www.nuget.org/packages/AnAspect.ValueUnions) (zero runtime dependency — `ValueUnionAttribute` is emitted internally into your assembly):

```powershell
dotnet add package AnAspect.ValueUnions
```

Declare a top-level, non-generic `readonly partial struct` with `[ValueUnion(...)]`:

```csharp
using System;
using AnAspect.ValueUnions;

namespace MyApp;

// Tier 1 (8 bytes, unmanaged): primitives, bool, char, Half, enums
[ValueUnion(typeof(int), typeof(bool), typeof(float))]
public readonly partial struct NumericValue;

// Tier 2 / Tier 3 Hybrid Layout: well-known <=16B structs, custom unmanaged structs, or reference types
[ValueUnion(typeof(Guid), typeof(decimal), typeof(string), SuppressPerformanceWarnings = true)]
public readonly partial struct IdOrAmount;
```

**Usage — automatically adapts to your target framework:**

```csharp
// C# 15 / .NET 11+ (Union Mode: emits [Union] + IUnion + non-boxing TryGetValue)
NumericValue n = 3.5f;
string label = n switch
{
    int i   => $"int:{i}",
    bool b  => $"bool:{b}",
    float f => $"float:{f}",
};

// C# 9–14 / netstandard2.1 / Unity (Classic Mode: emits implicit operators, Is*, TryGet*, Match)
NumericValue c = 42;
if (c.TryGetInt(out int value)) { /* ... */ }
string classicLabel = c.Match(i => $"int:{i}", b => $"bool:{b}", f => $"float:{f}");
```

---

## Architecture & Docs Map

```text
AnAspect.ValueUnions (v0.2.0)
├── 3-Tier Hybrid Layout  ──▶ Tier 1 (<=8B _bits) | Tier 2 (<=16B _bits/_bits0,_bits1) | Tier 3 (Explicit Payload)
├── Dual Output Modes     ──▶ Union Mode (C# 15 / .NET 11) │ Classic Mode (C# 9 / netstandard2.1 / Unity)
├── Diagnostics           ──▶ VU001..VU005 (Validation) │ VU006 (Perf transparency + SuppressPerformanceWarnings)
├── Benchmarks (.NET 11)  ──▶ benchmarks/AnAspect.ValueUnions.Benchmarks/README.md
└── Source Tree
    ├── src/ValueUnions.Generator/            # netstandard2.0 IIncrementalGenerator (zero runtime deps)
    ├── samples/
    │   ├── HandWritten/                      # Golden reference structs & built-in C# 15 `union` baselines
    │   ├── GeneratedNet11/                   # Union mode samples (Tier 1, Tier 2, Tier 3)
    │   ├── GeneratedClassic/                 # netstandard2.1 / C# 9.0 Classic mode samples
    │   └── RealWorldScenario/                # Structured telemetry comparison sample
    ├── tests/
    │   ├── AnAspect.ValueUnions.Tests/       # Hand-written reference & IL tests
    │   └── ValueUnions.Generator.Tests/      # Behavior, snapshots, diagnostics, and caching tests
    └── benchmarks/AnAspect.ValueUnions.Benchmarks/
```

---

## 3-Tier Hybrid Layout (`v0.2.0`)

| Tier | Case Types | Storage Layout | Equality & Hashing | `VU006` Warning |
|---|---|---|---|---|
| **Tier 1** | `bool`, `char`, `Half`, `byte`..`ulong`, `float`, `double`, `enum` | `uint _bits` (`<=4B`) or `ulong _bits` (`<=8B`) + `byte _tag` | `==` for ints/enums; `EqualityComparer<T>.Default` for floats/`Half` | None |
| **Tier 2** | Well-known `<=16B` unmanaged structs (`DateTime`, `TimeSpan`, `DateOnly`, `TimeOnly`, `decimal`, `Guid`, `DateTimeOffset`, `Int128`, `UInt128`, `System.Numerics` & `UnityEngine`/`Unity.Mathematics` vectors/quaternions/colors — **no external assembly refs**) | `uint _bits` (`<=4B`), `ulong _bits` (`<=8B`), or `ulong _bits0, _bits1` (`9–16B`) — **no `LayoutKind.Explicit`** | `EqualityComparer<T>.Default` (never raw bit equality) | Emits `VU006` + XML doc warning when payload `> 8B` |
| **Tier 3** | Any other unmanaged struct (`IsValueType && IsUnmanagedType && !IsRefLikeType`, including `nint`/`nuint` and closed generics) | Nested `[StructLayout(LayoutKind.Explicit)] private readonly struct Payload` at `[FieldOffset(0)]`; normal CLR layout on outer union | `EqualityComparer<T>.Default` for structs/floats | Emits `VU006` + XML doc warning |
| **Reference** | `string`, classes, interfaces, arrays, delegates (combinable with any tier) | Shared `object? _ref` (`null` sets `_tag = 0`) | `StringComparison.Ordinal` / `EqualityComparer<T>.Default` | `VU004` if all cases are reference types |

- Exact-size Tier 2 structs (`4B`/`8B`/`16B`) use `Unsafe.BitCast` on `.NET 8+`; non-exact sizes (e.g., 12-byte `Vector3`/`float3`) route through zero-initialized `Unsafe.WriteUnaligned`/`ReadUnaligned` (or safe `stackalloc` + `MemoryMarshal` on `netstandard2.1`) to avoid `NotSupportedException`.
- Set `SuppressPerformanceWarnings = true` on `[ValueUnion(...)]` to opt out of `VU006` and the generated performance XML doc remarks per union.

---

## Benchmark Highlights (`.NET 11.0.1`, Release)

Measured with `BenchmarkDotNet v0.15.8` (1,000,000 iterations/elements on Windows 11, Intel Core i7-1165G7, `.NET SDK 11.0.101`). Full tables (`ArrayFillAndSum`, `NonInlinedPass`, `LayoutComparison`, RyuJIT disasm, Error/StdDev/GC) live in [`benchmarks/AnAspect.ValueUnions.Benchmarks/README.md`](benchmarks/AnAspect.ValueUnions.Benchmarks/README.md).

| Benchmark (Create + Switch, 1M items) | Tier | `ValueUnion` | Built-in C# 15 `union` | Speedup | `ValueUnion` Alloc | `Builtin` Alloc |
|---|---|---:|---:|---:|---:|---:|
| `IntOrBool` (`int \| bool`) | Tier 1 | **972.1 μs** | 4,222.7 μs | **4.34x faster** | **0 B** | 24.0 MB |
| `NumericValue` (`int \| bool \| float`) | Tier 1 | **1,910.3 μs** | 4,553.0 μs | **2.38x faster** | **0 B** | 24.0 MB |
| `IntOrString` (Mixed 50/50) | Tier 1 + Ref | **1,050.4 μs** | 3,653.1 μs | **3.48x faster** | **0 B** | 12.0 MB |
| `GuidOrInt` (`Guid \| int`) | Tier 2 (16B) | **929.2 μs** | 3,995.8 μs | **4.30x faster** | **0 B** | 28.0 MB |
| `CustomStructOrInt` (`CustomPoint2D \| int`) | Tier 3 (Explicit) | **976.4 μs** | 4,907.4 μs | **5.03x faster** | **0 B** | 24.0 MB |
| `DecimalOrInt` (`decimal \| int`) | Tier 2 (16B) | 16,357.4 μs | **11,158.4 μs** | 0.68x (`Builtin` 1.47x) | **0 B** | 32.0 MB |
| `IntOrString` (StringsOnly) | Ref-only path | 1,226.0 μs | **986.2 μs** | 0.80x (`Builtin` 1.24x) | 0 B | 0 B |

- **Retained arrays (`T[1_000_000]`):** `IntOrBool` runs **26.99x faster** (`2.651 ms` vs `71.556 ms`, `7.63 MB` vs `30.52 MB`) and `NumericValue` runs **16.97x faster** (`4.080 ms` vs `69.238 ms`) by avoiding 1M boxed heap objects and GC write barriers.
- **Honest trade-off:** `DecimalOrInt` eliminates 32 MB of boxing, yet `decimal` math + copying a 24-byte struct by value is slower than an 8-byte boxed reference when Gen0 boxes do not survive—which is why `VU006` warns on `>8B` payloads.

---

## Technical Deep Dive

<details>
<summary><strong>1. Output Modes: Union Mode (.NET 11+) vs. Classic Mode (C# 9 / netstandard2.1 / Unity)</strong></summary>

`ValueUnionGenerator` detects target capabilities from the `Compilation`—no MSBuild configuration required:

| Capability | Union Mode (C# 15 / `.NET 11+`) | Classic Mode (C# 9–14 / `netstandard2.1` / Unity) |
|---|---|---|
| Detection | `System.Runtime.CompilerServices.UnionAttribute` present | `UnionAttribute` absent |
| Type signature | `[Union]`, `IUnion`, `IEquatable<T>` | `IEquatable<T>` only |
| Conversions | Single-param constructors (C# 15 provides union conversions) | `public static implicit operator` (except interfaces/`object`) |
| Access & Matching | `HasValue`, `Value`, `TryGetValue(out TCase)` | `HasValue`, `Value`, `TryGetValue`, `Is<Case>`, `TryGet<Case>`, `Match<TResult>`, `Match` (`Action`) |
| Bit reinterpretation | `Unsafe.BitCast` / `Unsafe.ReadUnaligned` | `Unsafe.BitCast` -> `Unsafe.As` / `BitConverter` -> `MemoryMarshal` (`stackalloc`) -> `unsafe` pointer fallback |
| Hashing | `HashCode.Combine` | `HashCode.Combine` if available, else `unchecked((_tag * 397) ^ ...)` |

</details>

<details>
<summary><strong>2. Supported Types &amp; Memory Layouts</strong></summary>

### Tier 1: `NumericValue` (`int | bool | float`) — 8 bytes (`unmanaged`)

```text
Offset (bytes):   0   1   2   3   4   5   6   7
                +---+---+---+---+---+---+---+---+
                |     _bits     |tag|  padding  |
                +---+---+---+---+---+---+---+---+
                  uint (4 B)     1 B     3 B
```

### Tier 1 + Reference: `IntOrString` (`int | string`) — 16 bytes (x64, managed)

```text
Offset (bytes):   0   1   2   3   4   5   6   7   8   9  10  11  12  13  14  15
                +---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+
                |             _ref              |     _bits     |tag|  padding  |
                +---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+---+
                         object? (8 B)            uint (4 B)     1 B     3 B
```

### Tier 2 (&gt;8B): `GuidOrVector3` (`Guid | Vector3 | int`) — 24 bytes (`unmanaged`, no `LayoutKind.Explicit`)

```text
Offset (bytes):   0..7            8..15           16   17..23
                +---------------+---------------+---+---------+
                |    _bits0     |    _bits1     |tag| padding |
                +---------------+---------------+---+---------+
                  ulong (8 B)     ulong (8 B)    1 B   7 B
```

- Up to **254 cases** (`_tag == 0` is reserved for the empty/`default(T)` state).
- `null` passed to a reference constructor sets `_tag = 0` (`HasValue == false`, `Value == null`).

</details>

<details>
<summary><strong>3. Diagnostics Reference (<code>VU001</code>–<code>VU006</code>)</strong></summary>

| ID | Severity | Meaning |
|---|---|---|
| [`VU001`](#vu001) | Error | Target must be a top-level, non-generic `readonly partial struct` (not `ref struct`). |
| [`VU002`](#vu002) | Error | Duplicate case type in `[ValueUnion]`. |
| [`VU003`](#vu003) | Error | Unsupported case type (managed struct, `Nullable<T>`, `ref struct`, pointer, `dynamic`, unbound generic, `> 254` cases, or unsafe fallback needed). |
| [`VU004`](#vu004) | Warning | All cases are reference types — built-in C# 15 `union` (or `object?`) is already optimal. |
| [`VU005`](#vu005) | Warning | Fewer than 2 or more than 8 cases declared. |
| [`VU006`](#vu006) | Warning | Union uses Tier 3 `LayoutKind.Explicit` `Payload` or `>8B` value payload; suppressible via `SuppressPerformanceWarnings = true`. |

- <a id="vu001"></a>**VU001:** Ensure the annotated type is a top-level, non-generic `readonly partial struct` without `ref`.
- <a id="vu002"></a>**VU002:** Remove duplicate `typeof(...)` entries (including aliases like `int` and `System.Int32`).
- <a id="vu003"></a>**VU003:** Managed structs (structs containing reference fields), `Nullable<T>`, `ref struct`, pointers, unbound generics (`List<>`), type parameters, `dynamic`, and `> 254` cases are rejected. On older targets lacking `Unsafe`/`BitConverter`/`MemoryMarshal`, enable `<AllowUnsafeBlocks>true</AllowUnsafeBlocks>`.
- <a id="vu004"></a>**VU004:** Reference-only unions add an extra `_tag` byte and padding without eliminating any boxing.
- <a id="vu005"></a>**VU005:** Unions outside 2–8 cases often indicate either an unnecessary wrapper (`< 2`) or a hierarchy/AST candidate (`> 8`).
- <a id="vu006"></a>**VU006:** Names the exact case type(s) triggering Tier 3 `LayoutKind.Explicit` (which can inhibit JIT struct promotion) or a `16B` (`24B+` total) payload. Set `SuppressPerformanceWarnings = true` on `[ValueUnion]` to suppress both `VU006` and the generated XML doc warning.

</details>

<details>
<summary><strong>4. Why Built-in C# 15 <code>union</code> Boxes &amp; Verified Release IL</strong></summary>

Per the [C# 15 Union types reference](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union), `public union BuiltinNumericValue(int, bool, float);` lowers to a struct containing a single `object? Value` field, boxing every value-type case on construction and running `isinst` / `unbox.any` on every `switch`.

When a custom `[Union]` struct implements the [non-boxing access pattern](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/union#non-boxing-access-pattern) (`HasValue` + `TryGetValue(out TCase)`), Roslyn lowers `switch` expressions directly to `TryGetValue` calls—producing **zero `box`**, **zero `isinst`**, and **zero `unbox.any`** instructions on the hot path (`ilspycmd -il` verified in Release).

</details>

<details>
<summary><strong>5. Honest Analysis, Known Limitations &amp; Roadmap</strong></summary>

- **Where `[ValueUnion]` wins:** Tight loops, `Span<T>` / columnar buffers, hot-path parsers, and multi-targeted (`netstandard2.1` + `net11.0`) libraries where primitives, enums, `Guid`, `DateTime`, or `Vector3` would otherwise allocate millions of heap boxes.
- **Where built-in `union` wins:** Reference-only unions (`StringsOnly`), or arithmetic-heavy `>16B`-union loops like `decimal` where 24-byte value copies cost more than ephemeral Gen0 boxes.
- **Known limitations:**
  - Distinct case types only (C# 15 unions are type unions).
  - Uninitialized alignment padding means instances must never be compared via raw `memcmp`.
  - Multi-field structs (`> 8` bytes) do not update atomically without synchronization.
- **Not yet implemented:** Managed structs (`IsValueType && !IsUnmanagedType`), generic union declarations (`struct Result<T, TError>`), Burst-friendly mode, `System.Text.Json` converters.

</details>

<details>
<summary><strong>6. Building, Testing, Packing &amp; Benchmarking</strong></summary>

```powershell
# Build solution (warnings treated as errors)
dotnet build AnAspect.ValueUnions.sln -c Release

# Pack NuGet package (outputs src/ValueUnions.Generator/bin/Release/AnAspect.ValueUnions.0.2.0.nupkg)
dotnet pack src/ValueUnions.Generator/ValueUnions.Generator.csproj -c Release

# Run xUnit test suite (Debug and Release)
dotnet test AnAspect.ValueUnions.sln -c Debug
dotnet test AnAspect.ValueUnions.sln -c Release

# Run BenchmarkDotNet suite (Release required)
dotnet run -c Release --project benchmarks/AnAspect.ValueUnions.Benchmarks/AnAspect.ValueUnions.Benchmarks.csproj -- --filter *
```

</details>

---

## License

MIT License — see [LICENSE](LICENSE).
