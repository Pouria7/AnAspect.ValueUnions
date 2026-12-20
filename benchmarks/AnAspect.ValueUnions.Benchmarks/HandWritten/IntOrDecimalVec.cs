using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

namespace AnAspect.ValueUnions.Benchmarks.HandWritten;



[Union]
public readonly partial struct IntOrDecimalVec : IUnion, IEquatable<IntOrDecimalVec>
{
    private const byte TagEmpty = 0, TagDecimal = 1, TagInt = 2;

    private readonly Vector128<byte> _bits;
    private readonly byte _tag;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrDecimalVec(decimal value)
    {
        _bits = Unsafe.BitCast<decimal, Vector128<byte>>(value);
        _tag = TagDecimal;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IntOrDecimalVec(int value)
    {
        _bits = Vector128.CreateScalar((uint)value).AsByte(); // بقیه لِین‌ها صفر
        _tag = TagInt;
    }

    public bool HasValue => _tag != TagEmpty;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out decimal value)
    {
        if (_tag == TagDecimal)
        {
            value = Unsafe.BitCast<Vector128<byte>, decimal>(_bits);
            return true;
        }
        value = default;
        return false;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryGetValue(out int value)
    {
        if (_tag == TagInt)
        {
            value = (int)_bits.AsUInt32().ToScalar();
            return true;
        }
        value = default;
        return false;
    }

    public object? Value => _tag switch
    {
        TagDecimal => Unsafe.BitCast<Vector128<byte>, decimal>(_bits),
        TagInt => (int)_bits.AsUInt32().ToScalar(),
        _ => null,
    };

    public bool Equals(IntOrDecimalVec other)
    {
        if (_tag != other._tag) return false;
        return _tag == TagDecimal
            ? Unsafe.BitCast<Vector128<byte>, decimal>(_bits) == Unsafe.BitCast<Vector128<byte>, decimal>(other._bits)
            : _bits == other._bits;
    }

    public override bool Equals(object? obj) => obj is IntOrDecimalVec o && Equals(o);

    public override int GetHashCode() => _tag switch
    {
        TagEmpty => 0,
        TagDecimal => HashCode.Combine(_tag, Unsafe.BitCast<Vector128<byte>, decimal>(_bits)),
        _ => HashCode.Combine(_tag, _bits),
    };

    public static bool operator ==(IntOrDecimalVec l, IntOrDecimalVec r) => l.Equals(r);
    public static bool operator !=(IntOrDecimalVec l, IntOrDecimalVec r) => !l.Equals(r);

    public override string ToString() => _tag switch
    {
        TagDecimal => Unsafe.BitCast<Vector128<byte>, decimal>(_bits).ToString(),
        TagInt => ((int)_bits.AsUInt32().ToScalar()).ToString(),
        _ => string.Empty,
    };
}