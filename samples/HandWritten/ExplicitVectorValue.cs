using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Allocation-free union of <see cref="int"/>, <see cref="bool"/>, <see cref="float"/>, and <see cref="Vector3"/>
/// using an explicit-layout <see cref="Payload"/> struct with <see cref="FieldOffsetAttribute"/>(0), stored in 16 bytes.
/// </summary>
[Union]
public readonly partial struct ExplicitVectorValue : IUnion, IEquatable<ExplicitVectorValue>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagBool = 2;
    private const byte TagFloat = 3;
    private const byte TagVector3 = 4;

    [StructLayout(LayoutKind.Explicit)]
    private readonly struct Payload
    {
        [FieldOffset(0)]
        public readonly int Int;

        [FieldOffset(0)]
        public readonly bool Bool;

        [FieldOffset(0)]
        public readonly float Float;

        [FieldOffset(0)]
        public readonly Vector3 Vector3;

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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Payload(Vector3 value)
        {
            Vector3 = value;
        }
    }

    private readonly Payload _payload;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitVectorValue(int value)
    {
        _payload = new Payload(value);
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitVectorValue(bool value)
    {
        _payload = new Payload(value);
        _tag = TagBool;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitVectorValue(float value)
    {
        _payload = new Payload(value);
        _tag = TagFloat;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ExplicitVectorValue(Vector3 value)
    {
        _payload = new Payload(value);
        _tag = TagVector3;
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
        TagVector3 => _payload.Vector3,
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

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out Vector3 value)
    {
        if (_tag == TagVector3)
        {
            value = _payload.Vector3;
            return true;
        }

        value = default;
        return false;
    }

    public bool Equals(ExplicitVectorValue other)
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
            TagVector3 => EqualityComparer<Vector3>.Default.Equals(_payload.Vector3, other._payload.Vector3),
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is ExplicitVectorValue other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagInt => HashCode.Combine(_tag, _payload.Int),
        TagBool => HashCode.Combine(_tag, _payload.Bool),
        TagFloat => HashCode.Combine(_tag, EqualityComparer<float>.Default.GetHashCode(_payload.Float)),
        TagVector3 => HashCode.Combine(_tag, EqualityComparer<Vector3>.Default.GetHashCode(_payload.Vector3)),
        _ => 0,
    };

    public static bool operator ==(ExplicitVectorValue left, ExplicitVectorValue right) => left.Equals(right);

    public static bool operator !=(ExplicitVectorValue left, ExplicitVectorValue right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => _payload.Int.ToString(),
        TagBool => _payload.Bool.ToString(),
        TagFloat => _payload.Float.ToString(),
        TagVector3 => _payload.Vector3.ToString(),
        _ => string.Empty,
    };
}
