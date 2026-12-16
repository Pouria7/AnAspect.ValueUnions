using AnAspect.ValueUnions;

namespace AnAspect.ValueUnions.Classic
{
    public enum ClassicStatus : byte
    {
        Unknown = 0,
        Ready = 1,
        Failed = 2,
    }

    public interface IClassicNamed
    {
        string Name { get; }
    }

    [ValueUnion(typeof(int), typeof(bool))]
    public readonly partial struct IntOrBool
    {
    }

    [ValueUnion(typeof(int), typeof(bool), typeof(float))]
    public readonly partial struct NumericValue
    {
    }

    [ValueUnion(typeof(long), typeof(double))]
    public readonly partial struct LongOrDouble
    {
    }

    [ValueUnion(typeof(int), typeof(string))]
    public readonly partial struct IntOrString
    {
    }

    [ValueUnion(typeof(ClassicStatus), typeof(int))]
    public readonly partial struct StatusOrCode
    {
    }

    [ValueUnion(typeof(int), typeof(IClassicNamed))]
    public readonly partial struct IntOrClassicNamed
    {
    }
}
