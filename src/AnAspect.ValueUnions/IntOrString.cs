using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions;

/// <summary>
/// Mixed value/reference union of <see cref="int"/> and <see cref="string"/> stored in 16 bytes (64-bit).
/// </summary>
/// <remarks>
/// On a 64-bit runtime, placing <see cref="_ref"/> (8 bytes) first, followed by <see cref="_bits"/> (4 bytes),
/// <see cref="_tag"/> (1 byte), and 3 bytes of trailing alignment padding packs the struct into 16 bytes
/// without boxing the <see cref="int"/> case.
/// </remarks>
[Union]
public readonly partial struct IntOrString : IUnion, IEquatable<IntOrString>
{
    private const byte TagEmpty = 0;
    private const byte TagInt = 1;
    private const byte TagString = 2;

    private readonly object? _ref;
    private readonly uint _bits;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrString(int value)
    {
        _ref = null;
        _bits = (uint)value;
        _tag = TagInt;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrString(string value)
    {
        if (value is not null)
        {
            _ref = value;
            _tag = TagString;
        }
        // If null is passed (via null!), leave _tag == TagEmpty so HasValue/Value/TryGetValue remain consistent.
    }

    public bool HasValue
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _tag != TagEmpty;
    }

    public object? Value => _tag switch
    {
        TagInt => (int)_bits,
        TagString => _ref,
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
    public bool TryGetValue([NotNullWhen(true)] out string? value)
    {
        if (_tag == TagString)
        {
            value = (string)_ref!;
            return true;
        }

        value = null;
        return false;
    }

    public bool Equals(IntOrString other)
    {
        if (_tag != other._tag)
        {
            return false;
        }

        return _tag switch
        {
            TagInt => _bits == other._bits,
            TagString => string.Equals((string?)_ref, (string?)other._ref, StringComparison.Ordinal),
            _ => true,
        };
    }

    public override bool Equals(object? obj) => obj is IntOrString other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagInt => HashCode.Combine(_tag, (int)_bits),
        TagString => HashCode.Combine(_tag, (string?)_ref),
        _ => 0,
    };

    public static bool operator ==(IntOrString left, IntOrString right) => left.Equals(right);

    public static bool operator !=(IntOrString left, IntOrString right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagInt => ((int)_bits).ToString(),
        TagString => (string)_ref!,
        _ => string.Empty,
    };
}
