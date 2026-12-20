using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace AnAspect.ValueUnions.Benchmarks.HandWritten;

[Union]
public readonly struct DecimalOrIntLE : global::System.Runtime.CompilerServices.IUnion, global::System.IEquatable<DecimalOrIntLE>
{
    private const byte TagEmpty = 0;
    private const byte TagDecimal = 1;
    private const byte TagInt = 2;

    [global::System.Runtime.InteropServices.StructLayout(global::System.Runtime.InteropServices.LayoutKind.Explicit)]
    private readonly struct Payload
    {
        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public readonly decimal F_Decimal;

        [global::System.Runtime.InteropServices.FieldOffset(0)]
        public readonly int F_Int;

        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public Payload(decimal value) : this()
        {
            F_Decimal = value;
        }

        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public Payload(int value) : this()
        {
            F_Int = value;
        }

    }

    private readonly Payload _payload;
    private readonly byte _tag;

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public DecimalOrIntLE(decimal value)
    {
        _payload = new Payload(value);
        _tag = TagDecimal;
    }

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public DecimalOrIntLE(int value)
    {
        _payload = new Payload(value);
        _tag = TagInt;
    }

    public bool HasValue
    {
        [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        get => _tag != TagEmpty;
    }

    public object? Value => _tag switch
    {
        TagDecimal => _payload.F_Decimal,
        TagInt => _payload.F_Int,
        _ => null,
    };

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out decimal value)
    {
        if (_tag == TagDecimal)
        {
            value = _payload.F_Decimal;
            return true;
        }

        value = default;
        return false;
    }

    [global::System.Runtime.CompilerServices.MethodImpl(global::System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out int value)
    {
        if (_tag == TagInt)
        {
            value = _payload.F_Int;
            return true;
        }

        value = default;
        return false;
    }

    public bool Equals(DecimalOrIntLE other)
    {
        if (_tag != other._tag)
        {
            return false;
        }

        return _tag switch
        {
            TagDecimal => global::System.Collections.Generic.EqualityComparer<decimal>.Default.Equals(_payload.F_Decimal, other._payload.F_Decimal),
            TagInt => _payload.F_Int == other._payload.F_Int,
            _ => true,
        };
    }

    public override bool Equals(object? obj) => obj is DecimalOrIntLE other && Equals(other);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagDecimal => global::System.HashCode.Combine(_tag, global::System.Collections.Generic.EqualityComparer<decimal>.Default.GetHashCode(_payload.F_Decimal)),
        TagInt => global::System.HashCode.Combine(_tag, _payload.F_Int),
        _ => 0,
    };

    public static bool operator ==(DecimalOrIntLE left, DecimalOrIntLE right) => left.Equals(right);

    public static bool operator !=(DecimalOrIntLE left, DecimalOrIntLE right) => !left.Equals(right);

    public override string ToString() => _tag switch
    {
        TagDecimal => _payload.F_Decimal.ToString() ?? string.Empty,
        TagInt => _payload.F_Int.ToString(),
        _ => string.Empty,
    };
}
