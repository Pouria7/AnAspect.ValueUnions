using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Allocation-free union of <see cref="int"/>, <see cref="bool"/>, and <see cref="float"/> stored in 8 bytes.
/// </summary>
/// <remarks>
/// All three case types fit within 32 bits, so <see cref="_bits"/> stores either the raw
/// <see cref="int"/> bits, a <see cref="bool"/> (0 or 1), or the IEEE-754 representation of a
/// <see cref="float"/> via <see cref="Unsafe.BitCast{TFrom, TTo}"/>.
/// Combined with the 1-byte <see cref="_tag"/> and 3 bytes of trailing padding, the struct is 8 bytes.
/// </remarks>
[Union]
public readonly partial struct NumericValue : IUnion, IEquatable<NumericValue>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagBool = 2;
    private const byte TagFloat = 3;

    private readonly uint _bits;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NumericValue(int value)
    {
        _bits = (uint)value;
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NumericValue(bool value)
    {
        _bits = value ? 1u : 0u;
        _tag = TagBool;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public NumericValue(float value)
    {
        _bits = Unsafe.BitCast<float, uint>(value);
        _tag = TagFloat;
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

    public bool Equals(NumericValue other)
    {
        if (_tag != other._tag)
        {
            return false;
        }

        // Float equality must use EqualityComparer<float>.Default rather than raw bit comparison
        // so that +0.0f == -0.0f and NaN.Equals(NaN) behave consistently with C# semantics.
        return _tag switch
        {
            TagFloat => EqualityComparer<float>.Default.Equals(
                Unsafe.BitCast<uint, float>(_bits),
                Unsafe.BitCast<uint, float>(other._bits)),
            _ => _bits == other._bits,
        };
    }

    public override bool Equals(object? obj) => obj is NumericValue other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagInt => HashCode.Combine(_tag, (int)_bits),
        TagBool => HashCode.Combine(_tag, _bits != 0),
        // Normalize float hash code via EqualityComparer<float>.Default so +0.0f / -0.0f and NaNs
        // with different payloads hash identically when they compare equal.
        TagFloat => HashCode.Combine(
            _tag,
            EqualityComparer<float>.Default.GetHashCode(Unsafe.BitCast<uint, float>(_bits))),
        _ => 0,
    };

    public static bool operator ==(NumericValue left, NumericValue right) => left.Equals(right);

    public static bool operator !=(NumericValue left, NumericValue right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => ((int)_bits).ToString(),
        TagBool => (_bits != 0).ToString(),
        TagFloat => Unsafe.BitCast<uint, float>(_bits).ToString(),
        _ => string.Empty,
    };
}
