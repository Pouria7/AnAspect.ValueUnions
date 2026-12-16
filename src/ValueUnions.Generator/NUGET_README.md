# AnAspect.ValueUnions

> **Experimental (`v0.1.0`):** This project is currently experimental while the v0.x feature set settles (custom structs, generics, and Burst mode are not yet implemented). APIs and diagnostics may evolve before `1.0.0`.

## Why We Built This

C# 15 introduces native `union` declarations (`public union NumericValue(int, bool, float);`), which lower to a struct holding a single `object? Value` field. That keeps the struct at 8 bytes, **but boxes every value-type case (`int`, `bool`, `float`, `double`, enums) onto the managed heap** and prevents the union from satisfying `where T : unmanaged`.

**AnAspect.ValueUnions** eliminates that boxing with a zero-dependency Roslyn incremental source generator:

- **Shared payload storage:** Packs primitives, `bool`, `char`, `Half`, and enums into a single `uint` or `ulong` + 1-byte `_tag` (`unmanaged` when value-only), adding one shared `object? _ref` only when reference cases exist.
- **Zero-box `.NET 11` / C# 15 Union Mode:** Automatically emits `[Union]`, `IUnion`, `HasValue`, and `TryGetValue` when `UnionAttribute` is present, so Roslyn lowers `switch` expressions directly to `TryGetValue` with zero heap allocations.
- **Classic Mode (C# 9 / `netstandard2.1` / Unity):** Automatically emits `implicit` operators, `Is*`, `TryGet*`, and `Match` when targeting pre-C# 15 runtimes.
- **Zero runtime dependency:** `ValueUnionAttribute` is generated internally into your project (`DevelopmentDependency = true`).

## Quick Start

```csharp
using AnAspect.ValueUnions;

[ValueUnion(typeof(int), typeof(bool), typeof(float))]
public readonly partial struct NumericValue;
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

Full benchmarks, diagnostics (`VU001`–`VU005`), and real-world samples: **[github.com/Pouria7/AnAspect.ValueUnions](https://github.com/Pouria7/AnAspect.ValueUnions)**
