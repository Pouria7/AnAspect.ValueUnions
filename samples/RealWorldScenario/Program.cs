using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using AnAspect.ValueUnions.Samples.RealWorld;

const int StreamingRequests = 1_000_000;
const int BatchRequests = 250_000;
const int TagsPerRequest = 4;

string[] regions = ["us-east", "eu-west", "ap-south", "us-west"];
int[] statusCodes = [200, 201, 204, 404, 500];

Console.WriteLine("AnAspect.ValueUnions — Real-World Scenario: Structured Telemetry & Metric Tags");
Console.WriteLine("--------------------------------------------------------------------------------");
Console.WriteLine($"Unsafe.SizeOf<TagValue>()          = {Unsafe.SizeOf<TagValue>(),2} B  (MetricTag = {Unsafe.SizeOf<MetricTag>(),2} B)");
Console.WriteLine($"Unsafe.SizeOf<BuiltinTagValue>()   = {Unsafe.SizeOf<BuiltinTagValue>(),2} B  (BuiltinMetricTag = {Unsafe.SizeOf<BuiltinMetricTag>(),2} B)");
Console.WriteLine($"Unsafe.SizeOf<object?>()           = {IntPtr.Size,2} B  (ObjectMetricTag = {Unsafe.SizeOf<ObjectMetricTag>(),2} B)");
Console.WriteLine();

// Warmup JIT
_ = RunObjectStreaming(1_000, regions, statusCodes);
_ = RunBuiltinStreaming(1_000, regions, statusCodes);
_ = RunValueUnionStreaming(1_000, regions, statusCodes);
_ = RunObjectBatch(1_000, regions, statusCodes);
_ = RunBuiltinBatch(1_000, regions, statusCodes);
_ = RunValueUnionBatch(1_000, regions, statusCodes);

Console.WriteLine($"1) Streaming aggregation ({StreamingRequests:N0} requests = {StreamingRequests * TagsPerRequest:N0} tags):");
var streamObj = Measure(() => RunObjectStreaming(StreamingRequests, regions, statusCodes));
var streamBuiltin = Measure(() => RunBuiltinStreaming(StreamingRequests, regions, statusCodes));
var streamUnion = Measure(() => RunValueUnionStreaming(StreamingRequests, regions, statusCodes));

VerifyChecksums(streamObj.Checksum, streamBuiltin.Checksum, streamUnion.Checksum);
PrintRow("object? (TagList-style)", streamObj);
PrintRow("C# 15 built-in union", streamBuiltin);
PrintRow("ValueUnion ([ValueUnion])", streamUnion);
Console.WriteLine();

Console.WriteLine($"2) Buffered batch flush ({BatchRequests:N0} requests = {BatchRequests * TagsPerRequest:N0} tags held in array):");
var batchObj = Measure(() => RunObjectBatch(BatchRequests, regions, statusCodes));
var batchBuiltin = Measure(() => RunBuiltinBatch(BatchRequests, regions, statusCodes));
var batchUnion = Measure(() => RunValueUnionBatch(BatchRequests, regions, statusCodes));

VerifyChecksums(batchObj.Checksum, batchBuiltin.Checksum, batchUnion.Checksum);
PrintRow("object? (TagList-style)", batchObj);
PrintRow("C# 15 built-in union", batchBuiltin);
PrintRow("ValueUnion ([ValueUnion])", batchUnion);

static RunMetrics Measure(Func<double> action)
{
    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();

    int g0Before = GC.CollectionCount(0);
    int g1Before = GC.CollectionCount(1);
    int g2Before = GC.CollectionCount(2);
    long allocBefore = GC.GetAllocatedBytesForCurrentThread();
    long start = Stopwatch.GetTimestamp();

    double checksum = action();

    TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
    long allocated = GC.GetAllocatedBytesForCurrentThread() - allocBefore;
    int g0 = GC.CollectionCount(0) - g0Before;
    int g1 = GC.CollectionCount(1) - g1Before;
    int g2 = GC.CollectionCount(2) - g2Before;

    return new RunMetrics(elapsed.TotalMilliseconds, allocated, g0, g1, g2, checksum);
}

static void PrintRow(string label, RunMetrics m)
{
    string allocText = m.AllocatedBytes >= 1024 * 1024
        ? string.Create(CultureInfo.InvariantCulture, $"{m.AllocatedBytes / (1024.0 * 1024.0):F2} MB")
        : string.Create(CultureInfo.InvariantCulture, $"{m.AllocatedBytes:N0} B");

    Console.WriteLine(string.Create(
        CultureInfo.InvariantCulture,
        $"   {label,-26} | {m.ElapsedMs,7:F2} ms | Allocated: {allocText,10} | GC (0/1/2): {m.Gen0}/{m.Gen1}/{m.Gen2}"));
}

static void VerifyChecksums(double a, double b, double c)
{
    if (Math.Abs(a - b) > 1e-3 || Math.Abs(a - c) > 1e-3)
    {
        throw new InvalidOperationException($"Checksum mismatch: {a} vs {b} vs {c}");
    }
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunObjectStreaming(int requests, string[] regions, int[] statusCodes)
{
    double sum = 0;
    for (int i = 0; i < requests; i++)
    {
        sum += ConsumeObjectTag(CreateObjectTag("status_code", statusCodes[i % statusCodes.Length]));
        sum += ConsumeObjectTag(CreateObjectTag("latency_ms", (i & 1023) * 0.25f));
        sum += ConsumeObjectTag(CreateObjectTag("cache_hit", (i & 3) == 0));
        sum += ConsumeObjectTag(CreateObjectTag("region", regions[i & 3]));
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunBuiltinStreaming(int requests, string[] regions, int[] statusCodes)
{
    double sum = 0;
    for (int i = 0; i < requests; i++)
    {
        sum += ConsumeBuiltinTag(CreateBuiltinTag("status_code", statusCodes[i % statusCodes.Length]));
        sum += ConsumeBuiltinTag(CreateBuiltinTag("latency_ms", (i & 1023) * 0.25f));
        sum += ConsumeBuiltinTag(CreateBuiltinTag("cache_hit", (i & 3) == 0));
        sum += ConsumeBuiltinTag(CreateBuiltinTag("region", regions[i & 3]));
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunValueUnionStreaming(int requests, string[] regions, int[] statusCodes)
{
    double sum = 0;
    for (int i = 0; i < requests; i++)
    {
        sum += ConsumeUnionTag(CreateUnionTag("status_code", statusCodes[i % statusCodes.Length]));
        sum += ConsumeUnionTag(CreateUnionTag("latency_ms", (i & 1023) * 0.25f));
        sum += ConsumeUnionTag(CreateUnionTag("cache_hit", (i & 3) == 0));
        sum += ConsumeUnionTag(CreateUnionTag("region", regions[i & 3]));
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunObjectBatch(int requests, string[] regions, int[] statusCodes)
{
    var batch = new ObjectMetricTag[requests * TagsPerRequest];
    int idx = 0;
    for (int i = 0; i < requests; i++)
    {
        batch[idx++] = CreateObjectTag("status_code", statusCodes[i % statusCodes.Length]);
        batch[idx++] = CreateObjectTag("latency_ms", (i & 1023) * 0.25f);
        batch[idx++] = CreateObjectTag("cache_hit", (i & 3) == 0);
        batch[idx++] = CreateObjectTag("region", regions[i & 3]);
    }

    double sum = 0;
    for (int i = 0; i < batch.Length; i++)
    {
        sum += ConsumeObjectTag(batch[i]);
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunBuiltinBatch(int requests, string[] regions, int[] statusCodes)
{
    var batch = new BuiltinMetricTag[requests * TagsPerRequest];
    int idx = 0;
    for (int i = 0; i < requests; i++)
    {
        batch[idx++] = CreateBuiltinTag("status_code", statusCodes[i % statusCodes.Length]);
        batch[idx++] = CreateBuiltinTag("latency_ms", (i & 1023) * 0.25f);
        batch[idx++] = CreateBuiltinTag("cache_hit", (i & 3) == 0);
        batch[idx++] = CreateBuiltinTag("region", regions[i & 3]);
    }

    double sum = 0;
    for (int i = 0; i < batch.Length; i++)
    {
        sum += ConsumeBuiltinTag(batch[i]);
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static double RunValueUnionBatch(int requests, string[] regions, int[] statusCodes)
{
    var batch = new MetricTag[requests * TagsPerRequest];
    int idx = 0;
    for (int i = 0; i < requests; i++)
    {
        batch[idx++] = CreateUnionTag("status_code", statusCodes[i % statusCodes.Length]);
        batch[idx++] = CreateUnionTag("latency_ms", (i & 1023) * 0.25f);
        batch[idx++] = CreateUnionTag("cache_hit", (i & 3) == 0);
        batch[idx++] = CreateUnionTag("region", regions[i & 3]);
    }

    double sum = 0;
    for (int i = 0; i < batch.Length; i++)
    {
        sum += ConsumeUnionTag(batch[i]);
    }
    return sum;
}

[MethodImpl(MethodImplOptions.NoInlining)]
static ObjectMetricTag CreateObjectTag(string key, object? value) => new(key, value);

[MethodImpl(MethodImplOptions.NoInlining)]
static BuiltinMetricTag CreateBuiltinTag(string key, BuiltinTagValue value) => new(key, value);

[MethodImpl(MethodImplOptions.NoInlining)]
static MetricTag CreateUnionTag(string key, TagValue value) => new(key, value);

[MethodImpl(MethodImplOptions.NoInlining)]
static double ConsumeObjectTag(ObjectMetricTag tag) => tag.Value switch
{
    int code => tag.Key.Length + code,
    float ms => tag.Key.Length + ms,
    bool hit => tag.Key.Length + (hit ? 1.0 : 0.0),
    string text => tag.Key.Length + text.Length,
    _ => 0,
};

[MethodImpl(MethodImplOptions.NoInlining)]
static double ConsumeBuiltinTag(BuiltinMetricTag tag) => tag.Value switch
{
    int code => tag.Key.Length + code,
    float ms => tag.Key.Length + ms,
    bool hit => tag.Key.Length + (hit ? 1.0 : 0.0),
    string text => tag.Key.Length + text.Length,
};

[MethodImpl(MethodImplOptions.NoInlining)]
static double ConsumeUnionTag(MetricTag tag) => tag.Value switch
{
    int code => tag.Key.Length + code,
    float ms => tag.Key.Length + ms,
    bool hit => tag.Key.Length + (hit ? 1.0 : 0.0),
    string text => tag.Key.Length + text.Length,
};

internal readonly record struct RunMetrics(
    double ElapsedMs,
    long AllocatedBytes,
    int Gen0,
    int Gen1,
    int Gen2,
    double Checksum);
