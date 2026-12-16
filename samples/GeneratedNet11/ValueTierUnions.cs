using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Generated;

public enum SampleStatus : byte
{
    Unknown = 0,
    Ready = 1,
    Failed = 2,
}

[Flags]
public enum LongFlags : long
{
    None = 0,
    Read = 1L << 0,
    HighBit = 1L << 40,
    Negative = -1L,
}

[ValueUnion(typeof(long), typeof(double))]
public readonly partial struct LongOrDouble;

[ValueUnion(typeof(SampleStatus), typeof(int))]
public readonly partial struct StatusOrCode;

[ValueUnion(typeof(LongFlags), typeof(bool))]
public readonly partial struct FlagsOrBool;

[ValueUnion(typeof(Half), typeof(char))]
public readonly partial struct HalfOrChar;

[ValueUnion(typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(uint), typeof(ulong))]
public readonly partial struct SmallInts;
