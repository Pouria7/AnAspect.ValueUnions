using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Samples.RealWorld;

[ValueUnion(typeof(int), typeof(float), typeof(bool), typeof(string))]
public readonly partial struct TagValue;

public union BuiltinTagValue(int, float, bool, string);

public readonly record struct MetricTag(string Key, TagValue Value);

public readonly record struct BuiltinMetricTag(string Key, BuiltinTagValue Value);

public readonly record struct ObjectMetricTag(string Key, object? Value);
