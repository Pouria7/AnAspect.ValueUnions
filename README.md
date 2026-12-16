# AnAspect.ValueUnions — Allocation-Free Custom Union Types for C# 15 / .NET 11

A focused, hand-written C# 15 / .NET 11 research repository exploring how custom `[Union]` structs eliminate heap boxing by combining a shared unmanaged payload with a 1-byte tag and the C# 15 **non-boxing union access pattern** (`HasValue` + `TryGetValue`).

> **Scope:** Hand-written types only (no Roslyn source generator yet), no `LayoutKind.Explicit`, clear invariants, xUnit verification, verified Release IL, and honest BenchmarkDotNet numbers.
>
> **Related project:** Looking for zero-discriminator, single-`object`-reference unions via IL weaving (optimal for reference types on pre-C# 15 runtimes)? See **[AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf)**.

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

## 4. Benchmark Results (Release, .NET 11.0.1)

Measured with `BenchmarkDotNet v0.15.8` (out-of-process Release child builds targeting `net11.0`, `WarmupCount=3`, `IterationCount=8`):
- **OS:** Windows 11 (`10.0.26320.10270`)
- **CPU:** 11th Gen Intel Core i7-1165G7 @ 2.80GHz (4 physical / 8 logical cores)
- **SDK / Runtime:** `.NET SDK 11.0.101` / `.NET 11.0.1 (11.0.126.57004)`, `X64 RyuJIT x86-64-v4`, Concurrent Workstation GC

### (a) Creating + Switching 1,000,000 Values in a Tight Loop

| Method | Mean | Gen0 | Allocated |
|---|---:|---:|---:|
| `Custom_IntOrBool` | **915.5 μs** | - | **0 B** |
| `Builtin_IntOrBool` | 3,340.2 μs | 3824.2188 | 24,000,000 B |
| `Custom_NumericValue` | **1,725.6 μs** | - | **0 B** |
| `Builtin_NumericValue` | 4,191.6 μs | 3820.3125 | 24,000,000 B |
| `Custom_IntOrString_Mixed` | **1,041.2 μs** | - | **0 B** |
| `Builtin_IntOrString_Mixed` | 3,448.6 μs | 1906.2500 | 12,000,000 B |
| `Custom_IntOrString_StringsOnly` | 1,244.4 μs | - | 0 B |
| `Builtin_IntOrString_StringsOnly` | **962.7 μs** | - | 0 B |

### (b) Allocating, Filling, and Summing a `T[1_000_000]` Array

| Method | Mean | Gen0 | Gen1 | Gen2 | Allocated |
|---|---:|---:|---:|---:|---:|
| `Custom_IntOrBool_Array` | **2.454 ms** | 500.0000 | 500.0000 | 500.0000 | **7.63 MB** |
| `Builtin_IntOrBool_Array` | 72.389 ms | 4875.0000 | 3250.0000 | 1125.0000 | 30.52 MB |
| `Custom_NumericValue_Array` | **4.123 ms** | 500.0000 | 500.0000 | 500.0000 | **7.63 MB** |
| `Builtin_NumericValue_Array` | 76.164 ms | 4875.0000 | 3250.0000 | 1125.0000 | 30.52 MB |
| `Custom_IntOrString_Mixed_Array` | **6.188 ms** | 500.0000 | 500.0000 | 500.0000 | **15.26 MB** |
| `Builtin_IntOrString_Mixed_Array` | 34.298 ms | 2750.0000 | 2000.0000 | 875.0000 | 19.07 MB |
| `Custom_IntOrString_StringsOnly_Array` | 6.699 ms | 500.0000 | 500.0000 | 500.0000 | 15.26 MB |
| `Builtin_IntOrString_StringsOnly_Array` | **3.927 ms** | 500.0000 | 500.0000 | 500.0000 | **7.63 MB** |

### (c) Passing 1,000,000 Values Through a Non-Inlined Method (`MethodImplOptions.NoInlining`)

| Method | Mean | Gen0 | Allocated |
|---|---:|---:|---:|
| `Custom_IntOrBool_NoInline` | **2.663 ms** | - | **0 B** |
| `Builtin_IntOrBool_NoInline` | 4.255 ms | 3820.3125 | 24,000,000 B |
| `Custom_NumericValue_NoInline` | **3.670 ms** | - | **0 B** |
| `Builtin_NumericValue_NoInline` | 7.114 ms | 3812.5000 | 24,000,000 B |
| `Custom_IntOrString_Mixed_NoInline` | 3.658 ms | - | **0 B** |
| `Builtin_IntOrString_Mixed_NoInline` | **3.364 ms** | 1910.1563 | 12,000,000 B |
| `Custom_IntOrString_StringsOnly_NoInline` | 2.982 ms | - | 0 B |
| `Builtin_IntOrString_StringsOnly_NoInline` | **2.395 ms** | - | 0 B |

---

## 5. Honest Analysis: When This Helps vs. When It Does Not

### Where custom value unions win decisively
1. **Value-only unions (`IntOrBool`, `NumericValue`):**
   - **0 B** heap allocations in loops and across non-inlined calls (vs. 24 MB per 1M items for built-in unions).
   - **18.5x–29.5x faster** and **4x smaller** (`7.63 MB` vs `30.52 MB`) on 1M-element arrays. Built-in arrays suffer not only 24 MB of boxed objects, but also GC write-barrier overhead on every store and Gen0/Gen1/Gen2 pressure from 1,000,000 live heap references.
2. **`unmanaged` constraint & native/ECS interop:**
   - Because `IntOrBool` and `NumericValue` contain only `uint` and `byte`, both satisfy `where T : unmanaged`. They work directly with `Span<T>`, `MemoryMarshal`, pointers, GPU `ComputeBuffer`s, Unity `NativeArray<T>`, and DOTS/ECS `IComponentData`.
   - Built-in `union` declarations always contain an `object?` field and can **never** be `unmanaged` (and `IntOrString` is likewise managed due to `object? _ref`).
3. **Large mixed arrays (`IntOrString_Mixed_Array`):**
   - **5.54x faster** (`6.188 ms` vs `34.298 ms`) and ~20% smaller (`15.26 MB` vs `19.07 MB`), even though `IntOrString` itself is 16 bytes, because the 500k `int` elements stay inline without allocating boxes or triggering Gen1/Gen2 collections.

### Where custom value unions do NOT win
1. **Reference-only workloads (`StringsOnly`):**
   - Neither union allocates boxes when storing `string`, so `BuiltinIntOrString` wins on every metric: **8 bytes vs 16 bytes** per element (`7.63 MB` vs `15.26 MB` array), **1.71x faster** on arrays, **1.29x faster** in loops, and **1.25x faster** across non-inlined calls. If your union only contains reference types, use the built-in `union` keyword (or [AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf) on pre-C# 15 runtimes).
2. **Non-inlined ABI boundary with 16-byte mixed structs (`Custom_IntOrString_Mixed_NoInline`):**
   - Even though `Custom_IntOrString_Mixed_NoInline` allocated **0 B** vs `12,000,000 B`, `Builtin_IntOrString_Mixed_NoInline` had slightly lower mean time (`3.364 ms` vs `3.658 ms`). This is likely because 16-byte structs exceed a single 64-bit register on the Windows x64 ABI (incurring stack-copy passing overhead alongside tag checks and `castclass string`), whereas short-lived 24 B Gen0 boxes are cheap when none survive — though native JIT disassembly has not been verified here.
3. **Unions containing large structs:**
   - Sharing an unmanaged payload works well when cases are unmanaged primitives up to 8 bytes (`int`, `uint`, `float`, `double`, `bool`). If a union includes a 32- or 64-byte struct, copying the entire union by value on every assignment and method call can easily cost more than boxing.

---

## 6. Known Limitations

- **No source generator yet:** Every constructor, `TryGetValue`, `Value`, `Equals`, `GetHashCode`, and `ToString` is hand-written boilerplate.
- **Distinct case types only:** C# 15 unions are *type unions*, not tagged discriminated unions with duplicate types (e.g., you cannot have two distinct `int` cases like `Meters(int)` vs `Seconds(int)` without wrapper structs).
- **Floating-point equality & hashing:** Raw bit equality fails for IEEE-754 floats (`+0.0f` and `-0.0f` have different bits `0x00000000` vs `0x80000000` yet are equal; distinct `NaN` payloads must hash identically if `Equals` uses `EqualityComparer<float>.Default`). `NumericValue` explicitly delegates both `Equals` and `GetHashCode` to `EqualityComparer<float>.Default` for the `TagFloat` case.
- **Uninitialized padding bytes:** Each struct has 3 bytes of trailing alignment padding that can hold arbitrary stack contents. Never compare or hash instances via raw memory (`memcmp`), and write `_tag` and `_bits` explicitly during binary serialization.
- **Struct size > 16 bytes & copy cost:** Larger structs spill out of registers and incur stack-copy overhead across non-inlined calls.
- **Non-atomic multi-field struct updates:** Unlike a single 8-byte `object?` reference assignment, a 16-byte `IntOrString` (`_ref` + `_bits` + `_tag`) cannot be written atomically without synchronization, so unsynchronized concurrent writes to a shared field can tear.
- **No `LayoutKind.Explicit`:** Kept intentionally sequential/safe in this phase (revisiting explicit layout/packing is relevant later for P/Invoke and larger multi-width payloads).

---

## 7. Future Work: Dual-Mode Roslyn Source Generator

A natural next step is an incremental Roslyn source generator (`IIncrementalGenerator`) targeting `[ValueUnion]` on `readonly partial struct` declarations, emitting code tailored to the project's `LangVersion` and TFM:

- **C# 15 / .NET 11+ mode:** Emit `[Union]`, `IUnion`, `HasValue`, `TryGetValue` overloads, and `Unsafe.BitCast` + `HashCode.Combine` for native `switch` exhaustiveness and zero-box pattern matching.
- **Classic mode (C# 9–14, e.g., Unity 6 LTS on `netstandard2.1` and Unity 7 on CoreCLR / .NET 10 / C# 14):** Emit `implicit operator` per case, `Is*` / `TryGetValue` / `Match` helpers, and `BitConverter` bit-cast fallbacks where `Unsafe.BitCast` is unavailable.
- **Burst / native interop profile (optional):** Avoid `EqualityComparer<T>.Default` and `HashCode.Combine` in unmanaged unions when targeting Unity Burst, and support explicit `[StructLayout]` packing for P/Invoke.
- **Analyzer diagnostics:** Warn if a case type is a large struct (`> 16` bytes) or if all cases are reference types (where a built-in `union` or `object`-backed wrapper is smaller).

---

## 8. Building, Testing, and Running Benchmarks

```powershell
# Build solution (warnings treated as errors)
dotnet build AnAspect.ValueUnions.sln -c Release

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

## License

MIT License — see [LICENSE](LICENSE).
