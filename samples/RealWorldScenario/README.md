# Real-World Scenario: Structured Telemetry & Metric Tags (Beyond Unity)

> **Note:** This sample project and document are **AI-Generated** (built and verified on `.NET 11.0.1`).

Most `.NET` developers think discriminated unions only matter in compilers or Unity/ECS. In everyday backend services, one of the most common hidden allocation hotspots is **structured telemetry, metrics, and tracing tags** (`KeyValuePair<string, object?>`, `TagList`, `Activity.SetTag`, `Meter`, structured log scopes).

---

## 1. Why This Scenario Matters

In a typical web API or message consumer, each request attaches metadata tags such as:

- `status_code`: `int` (`200`, `404`, `500`)
- `latency_ms`: `float` (`12.5f`)
- `cache_hit`: `bool` (`true` / `false`)
- `region`: `string` (`"us-east"`, `"eu-west"`)

With `object?` (or even with C# 15's built-in `public union BuiltinTagValue(int, float, bool, string);`), **3 out of every 4 tags (`int`, `float`, `bool`) are boxed onto the managed heap** (24 bytes per box on x64). At thousands of requests per second—or when buffering batches of metrics/spans before flushing to an exporter—that boxing creates constant Gen0/Gen1/Gen2 GC pressure and write-barrier overhead.

---

## 2. The `[ValueUnion]` Solution (`TagValue`)

With `ValueUnions`, the tag value is a 2-line declaration in [`TagValue.cs`](TagValue.cs):

```csharp
[ValueUnion(typeof(int), typeof(float), typeof(bool), typeof(string))]
public readonly partial struct TagValue;
```

> On C# 11+ / `.NET 7+` (omitted on Unity / C# 9), you can write the equivalent generic attribute form: `[ValueUnion<int, float, bool, string>]`.

- **Layout:** `object? _ref` (8 B) + `uint _bits` (4 B) + `byte _tag` (1 B) + 3 B padding = **16 bytes** (`MetricTag(string Key, TagValue Value)` = **24 bytes**).
- **`int`, `float`, and `bool`** live inline in `_bits` with **zero heap allocations**.
- **`string`** shares `_ref` without any extra wrapper object.
- **Exhaustive C# 15 `switch`:** Roslyn lowers pattern matching on `TagValue` directly to `TryGetValue` calls with zero boxing on the hot path:

```csharp
static double ConsumeUnionTag(MetricTag tag) => tag.Value switch
{
    int code => tag.Key.Length + code,
    float ms => tag.Key.Length + ms,
    bool hit => tag.Key.Length + (hit ? 1.0 : 0.0),
    string text => tag.Key.Length + text.Length,
};
```

---

## 3. Measured Results (`.NET 11.0.1`, Release)

Measured by running [`Program.cs`](Program.cs) in `Release` (`dotnet run -c Release --project samples/RealWorldScenario/RealWorldScenario.csproj`):

```text
AnAspect.ValueUnions — Real-World Scenario: Structured Telemetry & Metric Tags
--------------------------------------------------------------------------------
Unsafe.SizeOf<TagValue>()          = 16 B  (MetricTag = 24 B)
Unsafe.SizeOf<BuiltinTagValue>()   =  8 B  (BuiltinMetricTag = 16 B)
Unsafe.SizeOf<object?>()           =  8 B  (ObjectMetricTag = 16 B)

1) Streaming aggregation (1,000,000 requests = 4,000,000 tags):
   object? (TagList-style)    |  102.36 ms | Allocated:   68.66 MB | GC (0/1/2): 11/0/0
   C# 15 built-in union       |  102.49 ms | Allocated:   68.66 MB | GC (0/1/2): 11/0/0
   ValueUnion ([ValueUnion])  |  115.16 ms | Allocated:        0 B | GC (0/1/2): 0/0/0

2) Buffered batch flush (250,000 requests = 1,000,000 tags held in array):
   object? (TagList-style)    |   61.28 ms | Allocated:   32.42 MB | GC (0/1/2): 3/2/1
   C# 15 built-in union       |   73.13 ms | Allocated:   32.42 MB | GC (0/1/2): 3/2/1
   ValueUnion ([ValueUnion])  |   34.40 ms | Allocated:   22.89 MB | GC (0/1/2): 0/0/0
```

### What the numbers tell us honestly
- **Streaming aggregation (4M tags passed across `[NoInlining]` boundaries):** `ValueUnion` eliminates **68.66 MB** of allocations and all **11 Gen0** collections (`0 B` allocated, `0/0/0` GC). Notice wall-clock time is slightly slower here (`115.16 ms` vs `102.49 ms`) because `MetricTag` is 24 bytes (copied by reference on Windows x64 ABI across `[NoInlining]` calls) while short-lived Gen0 boxes are cheap when immediately discarded.
- **Buffered batch flush (1M tags retained in a batch array before export):** When tags actually survive into a buffer, boxing triggers **3 Gen0, 2 Gen1, and 1 Gen2** collections plus GC write-barrier overhead. `ValueUnion` drops memory from **32.42 MB -> 22.89 MB**, cuts GC collections to **0/0/0**, and runs **2.1x faster** than the built-in C# 15 `union` (`34.40 ms` vs `73.13 ms`).

---

## 4. Other Real-World Scenarios Where `ValueUnions` Shines (Beyond Unity)

1. **Formula, Rule, and Pricing / Spreadsheet Evaluators**
   - Expression trees, insurance/fintech pricing engines, and BI calculators evaluate `long | double | bool | string | EvalError` values millions of times across cell grids and cache results in arrays.
   - Numeric/boolean cells stay unboxed; string cells share `_ref`.
2. **Time-Series, Market Data, and Columnar / DataFrame Buffers (`unmanaged`)**
   - A value-only union such as `[ValueUnion(typeof(double), typeof(long), typeof(bool), typeof(QualityStatus))]` satisfies `where T : unmanaged`.
   - Zero GC pointers inside large arrays (`Span<T>`, `MemoryMarshal`, ring buffers, `MemoryMappedFile`), ~4x smaller footprint than built-in `union` arrays, and zero GC scan cost.
3. **Hot-Path Parsers, Lexers, and Protocol State Machines**
   - Low-level SQL/JSON/RESP/MQTT parsers returning `int | ParseStatus` or `long | double | TokenKind` pack both payload and status into **8 bytes**, avoiding exceptions, heap boxes, and missed switch arms.
4. **Multi-Targeted Libraries & SDKs (`netstandard2.1` + `net11.0`)**
   - A single `[ValueUnion(...)]` declaration emits `[Union]` + zero-box pattern matching for `.NET 11` consumers and `implicit` operators, `Is*`, `TryGet*`, and `Match` for `netstandard2.1` / `.NET 8–10` consumers—with **zero runtime dependency**.

### Where `ValueUnions` Does **Not** Shine
- **Standard I/O-bound CRUD apps** where database/network latency dominates.
- **Reference-only unions** (e.g., `Order | ValidationError | NotFound`)—a single `object?` in C# 15 `union` (or [AnAspect.OneOf](https://github.com/Pouria7/AnAspect.OneOf)) is smaller (`8 B` vs `16 B`) and faster (`VU004` warns you automatically).

---

## 5. Running This Sample

```powershell
dotnet run -c Release --project samples/RealWorldScenario/RealWorldScenario.csproj
```

---

*AI Generated — sample code, benchmark harness, and documentation in `samples/RealWorldScenario` were generated by AI and verified by compiling and running on `.NET 11.0.1`.*
