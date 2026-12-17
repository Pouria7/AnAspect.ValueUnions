using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Allocation-free union of <see cref="int"/>, <see cref="bool"/>, and <see cref="float"/>
/// using an explicit-layout <see cref="Payload"/> struct with <see cref="FieldOffsetAttribute"/>(0), stored in 8 bytes.
/// </summary>
[Union]
public readonly partial struct ExplicitNumericValue : IUnion, IEquatable<ExplicitNumericValue>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagBool = 2;
    private const byte TagFloat = 3;

    [StructLayout(LayoutKind.Explicit)]
    private readonly struct Payload
    {
        [FieldOffset(0)]
        public readonly int Int;

        [FieldOffset(0)]
        public readonly bool Bool;

        [FieldOffset(0)]
        public readonly float Float;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Payload(int value)
        {
            Int = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Payload(bool value)
        {
            Bool = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Payload(float value)
        {
            Float = value;
        }
    }

    private readonly Payload _payload;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitNumericValue(int value)
    {
        _payload = new Payload(value);
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitNumericValue(bool value)
    {
        _payload = new Payload(value);
        _tag = TagBool;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitNumericValue(float value)
    {
        _payload = new Payload(value);
        _tag = TagFloat;
    }

    public bool HasValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _tag != TagEmpty;
    }

    public object? Value => _tag switch
    {
        TagInt => _payload.Int,
        TagBool => _payload.Bool,
        TagFloat => _payload.Float,
        _ => null,
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out int value)
    {
        if (_tag == TagInt)
        {
            value = _payload.Int;
            return true;
        }

        value = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out bool value)
    {
        if (_tag == TagBool)
        {
            value = _payload.Bool;
            return true;
        }

        value = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out float value)
    {
        if (_tag == TagFloat)
        {
            value = _payload.Float;
            return true;
        }

        value = default;
        return false;
    }

    public bool Equals(ExplicitNumericValue other)
    {
        if (_tag != other._tag)
        {
            return false;
        }

        return _tag switch
        {
            TagEmpty => true,
            TagInt => _payload.Int == other._payload.Int,
            TagBool => _payload.Bool == other._payload.Bool,
            TagFloat => EqualityComparer<float>.Default.Equals(_payload.Float, other._payload.Float),
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is ExplicitNumericValue other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagInt => HashCode.Combine(_tag, _payload.Int),
        TagBool => HashCode.Combine(_tag, _payload.Bool),
        TagFloat => HashCode.Combine(_tag, EqualityComparer<float>.Default.GetHashCode(_payload.Float)),
        _ => 0,
    };

    public static bool operator ==(ExplicitNumericValue left, ExplicitNumericValue right) => left.Equals(right);

    public static bool operator !=(ExplicitNumericValue left, ExplicitNumericValue right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => _payload.Int.ToString(),
        TagBool => _payload.Bool.ToString(),
        TagFloat => _payload.Float.ToString(),
        _ => string.Empty,
    };
}
