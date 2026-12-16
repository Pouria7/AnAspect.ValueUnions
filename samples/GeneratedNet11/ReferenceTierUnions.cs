using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Generated;

public interface INamed
{
    string Name { get; }
}

// Intentionally exercises all-reference-case code generation; VU004 is suppressed at project level.
[ValueUnion(typeof(string), typeof(Uri))]
public readonly partial struct StringOrUri;

[ValueUnion(typeof(int), typeof(float), typeof(string), typeof(int[]))]
public readonly partial struct MixedValueAndRef;

[ValueUnion(typeof(int), typeof(INamed))]
public readonly partial struct IntOrNamed;
