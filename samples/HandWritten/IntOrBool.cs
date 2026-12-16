using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Allocation-free union of <see cref="int"/> and <see cref="bool"/> stored in 8 bytes.
/// </summary>
/// <remarks>
/// Sequential layout places the 4-byte payload (<see cref="_bits"/>) before the 1-byte
/// discriminator (<see cref="_tag"/>), plus 3 bytes of trailing alignment padding = 8 bytes total.
/// <c>_tag == 0</c> represents the empty/default state so <c>default(IntOrBool).Value</c> is <see langword="null"/>.
/// </remarks>
[Union]
public readonly partial struct IntOrBool : IUnion, IEquatable<IntOrBool>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagBool = 2;

    private readonly uint _bits;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrBool(int value)
    {
        _bits = (uint)value;
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrBool(bool value)
    {
        _bits = value ? 1u : 0u;
        _tag = TagBool;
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

    public bool Equals(IntOrBool other) => _tag == other._tag && _bits == other._bits;

    public override bool Equals(object? obj) => obj is IntOrBool other && Equals(other);

    public override int GetHashCode() => _tag == TagEmpty ? 0 : HashCode.Combine(_tag, _bits);

    public static bool operator ==(IntOrBool left, IntOrBool right) => left.Equals(right);

    public static bool operator !=(IntOrBool left, IntOrBool right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => ((int)_bits).ToString(),
        TagBool => (_bits != 0).ToString(),
        _ => string.Empty,
    };
}
