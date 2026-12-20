using System.Numerics;
using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Generated;

public readonly record struct CustomPoint2D(int X, int Y);

public struct MutableMetric
{
    public int Id;
    public double Value;
}

public readonly struct CaseInsensitiveCode : IEquatable<CaseInsensitiveCode>
{
    public readonly int Raw;
    public readonly int IgnoredTag;

    public CaseInsensitiveCode(int raw, int ignoredTag)
    {
        Raw = raw;
        IgnoredTag = ignoredTag;
    }

    public bool Equals(CaseInsensitiveCode other) => Raw == other.Raw;

    public override bool Equals(object? obj) => obj is CaseInsensitiveCode other && Equals(other);

    public override int GetHashCode() => Raw.GetHashCode();

    public override string ToString() => $"Code({Raw})";
}

public readonly record struct UnmanagedPair<T>(T First, T Second) where T : unmanaged;

// Tier 2 <= 8 bytes (no VU006)
[ValueUnion(typeof(DateTime), typeof(TimeSpan), typeof(DateOnly), typeof(TimeOnly), typeof(Vector2), typeof(int))]
public readonly partial struct DateOrInt;

// Tier 2 > 8 bytes (9-16B, no LayoutKind.Explicit)
[ValueUnion(typeof(Guid), typeof(decimal), typeof(DateTimeOffset), typeof(Int128), typeof(UInt128), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct GuidOrDecimal;

[ValueUnion(typeof(Vector2), typeof(Vector3), typeof(Vector4), typeof(Quaternion), typeof(float), SuppressPerformanceWarnings = true)]
public readonly partial struct VectorUnion;

[ValueUnion(typeof(Guid), typeof(Vector3), typeof(string), SuppressPerformanceWarnings = true)]
public readonly partial struct MixedTier2Ref;

// Tier 3 custom unmanaged structs
[ValueUnion(typeof(CustomPoint2D), typeof(MutableMetric), typeof(int), typeof(string), SuppressPerformanceWarnings = true)]
public readonly partial struct CustomStructUnion;

[ValueUnion(typeof(CaseInsensitiveCode), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct CustomEqualityUnion;

[ValueUnion(typeof(UnmanagedPair<int>), typeof(UnmanagedPair<long>), SuppressPerformanceWarnings = true)]
public readonly partial struct GenericStructUnion;

[ValueUnion(typeof(nint), typeof(nuint), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct NativeIntUnion;

// Benchmark-paired unions
[ValueUnion(typeof(Guid), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct  GuidOrInt;

[ValueUnion(typeof(decimal), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct DecimalOrInt;

[ValueUnion(typeof(CustomPoint2D), typeof(int), SuppressPerformanceWarnings = true)]
public readonly partial struct CustomPointOrInt;
