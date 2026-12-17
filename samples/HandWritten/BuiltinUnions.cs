using System.Numerics;

namespace AnAspect.ValueUnions;

/// <summary>
/// Built-in C# 15 <c>union</c> declarations mirroring the custom value-union shapes for comparison.
/// Each lowers to a struct containing a single <c>object? Value</c> field, boxing value-type cases.
/// </summary>
public union BuiltinIntOrBool(int, bool);

public union BuiltinNumericValue(int, bool, float);

public union BuiltinIntOrString(int, string);

public union BuiltinVectorValue(int, bool, float, Vector3);

public readonly record struct BuiltinCustomPoint2D(int X, int Y);

public union BuiltinGuidOrInt(Guid, int);

public union BuiltinDecimalOrInt(decimal, int);

public union BuiltinCustomPointOrInt(BuiltinCustomPoint2D, int);
