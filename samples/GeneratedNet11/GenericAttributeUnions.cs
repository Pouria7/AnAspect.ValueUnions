using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Generated;

// C# 11+ generic attribute form; feeds exactly the same pipeline as [ValueUnion(typeof(int), typeof(long))].
[ValueUnion<int, long>]
public readonly partial struct GenericIntOrLong;

[ValueUnion<List<int>, Dictionary<string, int>, int[]>]
public readonly partial struct GenericCollectionCases;
