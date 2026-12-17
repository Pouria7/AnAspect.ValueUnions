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

    public readonly struct ClassicPoint
    {
        public readonly int X;
        public readonly int Y;

        public ClassicPoint(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    [ValueUnion(typeof(System.DateTime), typeof(System.TimeSpan))]
    public readonly partial struct DateOrTimeSpan
    {
    }

    [ValueUnion(typeof(System.Guid), typeof(System.Numerics.Vector3), typeof(int), SuppressPerformanceWarnings = true)]
    public readonly partial struct GuidOrVector3
    {
    }

    [ValueUnion(typeof(ClassicPoint), typeof(int), typeof(string), SuppressPerformanceWarnings = true)]
    public readonly partial struct ClassicCustomStructUnion
    {
    }
}
