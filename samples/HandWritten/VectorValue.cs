using System.Numerics;
using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Allocation-free union of <see cref="int"/>, <see cref="bool"/>, <see cref="float"/>, and <see cref="Vector3"/>
/// without <c>LayoutKind.Explicit</c>, stored in 16 bytes.
/// </summary>
/// <remarks>
/// <see cref="_bits"/> stores <see cref="int"/>, <see cref="bool"/> (0 or 1), <see cref="float"/>,
/// or <see cref="Vector3.X"/> via <see cref="Unsafe.BitCast{TFrom, TTo}"/>, while <see cref="_y"/> and
/// <see cref="_z"/> hold the remaining <see cref="Vector3"/> components.
/// Combined with the 1-byte <see cref="_tag"/> and 3 bytes of trailing padding, the struct is 16 bytes.
/// </remarks>
[Union]
public readonly partial struct VectorValue : IUnion, IEquatable<VectorValue>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagBool = 2;
    private const byte TagFloat = 3;
    private const byte TagVector3 = 4;

    private readonly uint _bits;
    private readonly float _y;
    private readonly float _z;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VectorValue(int value)
    {
        _bits = (uint)value;
        _y = 0f;
        _z = 0f;
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VectorValue(bool value)
    {
        _bits = value ? 1u : 0u;
        _y = 0f;
        _z = 0f;
        _tag = TagBool;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VectorValue(float value)
    {
        _bits = Unsafe.BitCast<float, uint>(value);
        _y = 0f;
        _z = 0f;
        _tag = TagFloat;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public VectorValue(Vector3 value)
    {
        _bits = Unsafe.BitCast<float, uint>(value.X);
        _y = value.Y;
        _z = value.Z;
        _tag = TagVector3;
    }

    public bool HasValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _tag != TagEmpty;
    }

    public object? Value => _tag switch
    {
        TagInt => (int)_bits,
        TagBool => _bits != 0,
        TagFloat => Unsafe.BitCast<uint, float>(_bits),
        TagVector3 => new Vector3(Unsafe.BitCast<uint, float>(_bits), _y, _z),
        _ => null,
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out int value)
    {
        if (_tag == TagInt)
        {
            value = (int)_bits;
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
            value = _bits != 0;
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
            value = Unsafe.BitCast<uint, float>(_bits);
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
            value = new Vector3(Unsafe.BitCast<uint, float>(_bits), _y, _z);
            return true;
        }

        value = default;
        return false;
    }

    public bool Equals(VectorValue other)
    {
        if (_tag != other._tag)
        {
            return false;
        }

        return _tag switch
        {
            TagEmpty => true,
            TagInt => _bits == other._bits,
            TagBool => _bits == other._bits,
            TagFloat => EqualityComparer<float>.Default.Equals(
                Unsafe.BitCast<uint, float>(_bits),
                Unsafe.BitCast<uint, float>(other._bits)),
            TagVector3 => EqualityComparer<Vector3>.Default.Equals(
                new Vector3(Unsafe.BitCast<uint, float>(_bits), _y, _z),
                new Vector3(Unsafe.BitCast<uint, float>(other._bits), other._y, other._z)),
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is VectorValue other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagInt => HashCode.Combine(_tag, (int)_bits),
        TagBool => HashCode.Combine(_tag, _bits != 0),
        TagFloat => HashCode.Combine(
            _tag,
            EqualityComparer<float>.Default.GetHashCode(Unsafe.BitCast<uint, float>(_bits))),
        TagVector3 => HashCode.Combine(
            _tag,
            EqualityComparer<Vector3>.Default.GetHashCode(new Vector3(Unsafe.BitCast<uint, float>(_bits), _y, _z))),
        _ => 0,
    };

    public static bool operator ==(VectorValue left, VectorValue right) => left.Equals(right);

    public static bool operator !=(VectorValue left, VectorValue right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => ((int)_bits).ToString(),
        TagBool => (_bits != 0).ToString(),
        TagFloat => Unsafe.BitCast<uint, float>(_bits).ToString(),
        TagVector3 => new Vector3(Unsafe.BitCast<uint, float>(_bits), _y, _z).ToString(),
        _ => string.Empty,
    };
}
