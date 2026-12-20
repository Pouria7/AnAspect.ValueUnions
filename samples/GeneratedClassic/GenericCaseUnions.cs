using System.Collections.Generic;
using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Classic
{
    // C# 9 / netstandard2.1 (Unity-like): closed generic, nested generic and array case types via typeof.
    // The generic [ValueUnion<...>] attribute classes are NOT compiled into this assembly.
    [ValueUnion(typeof(List<int>), typeof(Dictionary<string, List<int>>), typeof(int[]), typeof(long))]
    public readonly partial struct ClassicGenericCases
    {
    }
}
