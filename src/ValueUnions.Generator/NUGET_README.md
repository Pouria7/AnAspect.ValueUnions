# AnAspect.ValueUnions

> **Experimental (`v0.2.0`):** Zero-dependency Roslyn incremental source generator (`IIncrementalGenerator`) for allocation-free custom union structs. APIs and diagnostics may evolve before `1.0.0`.

## Why AnAspect.ValueUnions

C# 15 native `union` declarations lower to a struct holding `object? Value`, which **boxes every value-type case onto the managed heap**. **AnAspect.ValueUnions** eliminates that boxing with a **3-tier Hybrid Layout** while supporting both `.NET 11+` and Classic C# 9 / `netstandard2.1` / Unity targets:

| Tier | Supported Types | Storage | `VU006` Warning |
|---|---|---|---|
| **Tier 1** | Primitives, `bool`, `char`, `Half`, `enum` (`<=8B`) | `uint` or `ulong _bits` + `byte _tag` | None |
| **Tier 2** | `DateTime`, `TimeSpan`, `DateOnly`, `TimeOnly`, `decimal`, `Guid`, `DateTimeOffset`, `Int128`, `UInt128`, `System.Numerics` & Unity `Vector`/`Quaternion`/`Color` types (matched by metadata name, zero external refs) | `_bits` (`<=8B`) or `_bits0, _bits1` (`9–16B`) — no `LayoutKind.Explicit` | When payload `>8B` |
| **Tier 3** | Arbitrary unmanaged structs (including `nint`/`nuint` & closed generics) | Nested `[StructLayout(LayoutKind.Explicit)]` `Payload` | Always (opt out via `SuppressPerformanceWarnings = true`) |
| **Reference** | `string`, classes, interfaces, arrays, delegates | Shared `object? _ref` | `VU004` if ref-only |

- **Union Mode (C# 15 / `.NET 11+`):** Automatically emits `[Union]`, `IUnion`, `HasValue`, and non-boxing `TryGetValue`.
- **Classic Mode (C# 9–14 / `netstandard2.1` / Unity):** Automatically emits `implicit` operators, `Is*`, `TryGet*`, and `Match` with safe `MemoryMarshal` / `BitConverter` fallbacks (no `AllowUnsafeBlocks` required).
- **Correct struct equality:** Always delegates floats and structs to `EqualityComparer<T>.Default` (never raw bit comparison).

## Quick Start

```csharp
using System;
using AnAspect.ValueUnions;

[ValueUnion(typeof(int), typeof(bool), typeof(float))]
public readonly partial struct NumericValue;

[ValueUnion(typeof(Guid), typeof(decimal), typeof(string), SuppressPerformanceWarnings = true)]
public readonly partial struct IdOrAmount;
```

On `.NET 11+`:
```csharp
NumericValue n = 3.5f;
string text = n switch { int i => $"{i}", bool b => $"{b}", float f => $"{f}" };
```

On C# 9 / `netstandard2.1` / Unity:
```csharp
NumericValue n = 3.5f;
string text = n.Match(i => $"{i}", b => $"{b}", f => $"{f}");
```

## Benchmark Highlights (`.NET 11.0.1`, 1M items)

- `IntOrBool` (`int | bool`): **972.1 μs** vs `4,222.7 μs` (**4.34x faster**, **0 B** vs `24 MB` allocated)
- `GuidOrInt` (`Guid | int`): **929.2 μs** vs `3,995.8 μs` (**4.30x faster**, **0 B** vs `28 MB` allocated)
- `CustomStructOrInt` (`CustomPoint2D | int`): **976.4 μs** vs `4,907.4 μs` (**5.03x faster**, **0 B** vs `24 MB` allocated)

Full documentation, diagnostics (`VU001`–`VU006`), memory layouts, and benchmarks: **[github.com/Pouria7/AnAspect.ValueUnions](https://github.com/Pouria7/AnAspect.ValueUnions)**
