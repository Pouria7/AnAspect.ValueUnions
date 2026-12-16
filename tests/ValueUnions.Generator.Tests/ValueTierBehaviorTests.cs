using System.Runtime.CompilerServices;
using AnAspect.ValueUnions.Generated;

namespace ValueUnions.Generator.Tests;

public class ValueTierBehaviorTests
{
    private static int SizeOfUnmanaged<T>() where T : unmanaged => Unsafe.SizeOf<T>();

    [Fact]
    public void LongOrDouble_LayoutConversionsEqualityAndZeroAllocation()
    {
        Assert.Equal(16, Unsafe.SizeOf<LongOrDouble>());
        Assert.Equal(16, SizeOfUnmanaged<LongOrDouble>());

        LongOrDouble l = -123_456_789_012_345L;
        LongOrDouble d = 42.5;
        LongOrDouble empty = default;

        Assert.True(l.HasValue);
        Assert.Equal(-123_456_789_012_345L, l.Value);
        Assert.True(l.TryGetValue(out long lv) && lv == -123_456_789_012_345L);
        Assert.False(l.TryGetValue(out double _));

        Assert.True(d.HasValue);
        Assert.Equal(42.5, d.Value);
        Assert.True(d.TryGetValue(out double dv) && dv == 42.5);
        Assert.False(d.TryGetValue(out long _));

        Assert.False(empty.HasValue);
        Assert.Null(empty.Value);
        Assert.True(empty is null);
        Assert.Equal(string.Empty, empty.ToString());

        string formatted = d switch
        {
            long x => $"long:{x}",
            double y => FormattableString.Invariant($"double:{y}"),
        };
        Assert.Equal("double:42.5", formatted);

        // +0.0 vs -0.0
        LongOrDouble posZero = 0.0;
        LongOrDouble negZero = -0.0;
        Assert.NotEqual(BitConverter.DoubleToUInt64Bits(0.0), BitConverter.DoubleToUInt64Bits(-0.0));
        Assert.Equal(posZero, negZero);
        Assert.True(posZero == negZero);
        Assert.Equal(posZero.GetHashCode(), negZero.GetHashCode());

        // Distinct NaN payloads
        double payloadNaN = BitConverter.UInt64BitsToDouble(0x7FF8_0000_0000_0001ul);
        LongOrDouble nan1 = double.NaN;
        LongOrDouble nan2 = payloadNaN;
        Assert.Equal(nan1, nan2);
        Assert.Equal(nan1.GetHashCode(), nan2.GetHashCode());

        // Same bits, different tag
        LongOrDouble longOne = 1L;
        LongOrDouble subnormalOne = BitConverter.UInt64BitsToDouble(1ul);
        Assert.NotEqual(longOne, subnormalOne);

        // Zero allocations in 1M-iteration switch loop
        _ = RunLongOrDoubleLoop(100);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = RunLongOrDoubleLoop(1_000_000);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double RunLongOrDoubleLoop(int count)
    {
        double acc = 0;
        for (int i = 0; i < count; i++)
        {
            LongOrDouble u = (i & 1) == 0 ? (long)i : i * 0.25;
            acc += u switch
            {
                long v => v,
                double d => d,
            };
        }
        return acc;
    }

    [Fact]
    public void EnumUnions_ByteAndLongUnderlying_WorkAndPreserveLayout()
    {
        Assert.Equal(8, Unsafe.SizeOf<StatusOrCode>());
        Assert.Equal(8, SizeOfUnmanaged<StatusOrCode>());

        StatusOrCode unknown = SampleStatus.Unknown;
        StatusOrCode ready = SampleStatus.Ready;
        StatusOrCode code = -99;
        StatusOrCode empty = default;

        Assert.True(unknown.HasValue);
        Assert.Equal(SampleStatus.Unknown, unknown.Value);
        Assert.NotEqual(empty, unknown);
        Assert.NotEqual(unknown, (StatusOrCode)0);
        Assert.True(ready.TryGetValue(out SampleStatus s) && s == SampleStatus.Ready);
        Assert.Equal("Failed", ((StatusOrCode)SampleStatus.Failed).ToString());
        Assert.Equal("-99", code.ToString());

        string result = ready switch
        {
            SampleStatus st => $"status:{st}",
            int c => $"code:{c}",
        };
        Assert.Equal("status:Ready", result);

        // 8-byte enum forces ulong payload (16 bytes total)
        Assert.Equal(16, Unsafe.SizeOf<FlagsOrBool>());
        Assert.Equal(16, SizeOfUnmanaged<FlagsOrBool>());

        FlagsOrBool fHigh = LongFlags.HighBit;
        FlagsOrBool fNeg = LongFlags.Negative;
        FlagsOrBool fBool = true;

        Assert.True(fHigh.TryGetValue(out LongFlags hf) && hf == LongFlags.HighBit);
        Assert.True(fNeg.TryGetValue(out LongFlags nf) && nf == LongFlags.Negative);
        Assert.True(fBool.TryGetValue(out bool bf) && bf);
        Assert.Equal(LongFlags.HighBit, fHigh.Value);
    }

    [Fact]
    public void HalfOrChar_LayoutAndHalfEqualityAndCharRoundTrip()
    {
        Assert.Equal(8, Unsafe.SizeOf<HalfOrChar>());
        Assert.Equal(8, SizeOfUnmanaged<HalfOrChar>());

        HalfOrChar h = (Half)1.5f;
        HalfOrChar ch = 'Z';

        Assert.True(h.TryGetValue(out Half hv) && hv == (Half)1.5f);
        Assert.True(ch.TryGetValue(out char cv) && cv == 'Z');
        Assert.Equal("Z", ch.ToString());

        // +0 / -0 for Half
        Half posZero = (Half)0.0f;
        Half negZero = (Half)(-0.0f);
        Assert.NotEqual(BitConverter.HalfToUInt16Bits(posZero), BitConverter.HalfToUInt16Bits(negZero));
        HalfOrChar hz1 = posZero;
        HalfOrChar hz2 = negZero;
        Assert.Equal(hz1, hz2);
        Assert.Equal(hz1.GetHashCode(), hz2.GetHashCode());

        // Distinct NaN payloads for Half
        Half payloadNaN = BitConverter.UInt16BitsToHalf(0x7E01);
        Assert.True(Half.IsNaN(payloadNaN));
        HalfOrChar hn1 = Half.NaN;
        HalfOrChar hn2 = payloadNaN;
        Assert.Equal(hn1, hn2);
        Assert.Equal(hn1.GetHashCode(), hn2.GetHashCode());
    }

    [Fact]
    public void SmallInts_RoundTripsSignedAndUnsignedPrimitives()
    {
        Assert.Equal(16, Unsafe.SizeOf<SmallInts>());
        Assert.Equal(16, SizeOfUnmanaged<SmallInts>());

        SmallInts b = byte.MaxValue;
        SmallInts sb = sbyte.MinValue;
        SmallInts sh = short.MinValue;
        SmallInts ush = ushort.MaxValue;
        SmallInts ui = uint.MaxValue;
        SmallInts ul = ulong.MaxValue;

        Assert.True(b.TryGetValue(out byte bv) && bv == byte.MaxValue);
        Assert.True(sb.TryGetValue(out sbyte sbv) && sbv == sbyte.MinValue);
        Assert.True(sh.TryGetValue(out short shv) && shv == short.MinValue);
        Assert.True(ush.TryGetValue(out ushort ushv) && ushv == ushort.MaxValue);
        Assert.True(ui.TryGetValue(out uint uiv) && uiv == uint.MaxValue);
        Assert.True(ul.TryGetValue(out ulong ulv) && ulv == ulong.MaxValue);

        Assert.Equal(byte.MaxValue, b.Value);
        Assert.Equal(sbyte.MinValue, sb.Value);
        Assert.Equal(short.MinValue, sh.Value);
        Assert.Equal(ushort.MaxValue, ush.Value);
        Assert.Equal(uint.MaxValue, ui.Value);
        Assert.Equal(ulong.MaxValue, ul.Value);

        // Zero across distinct integer types must remain distinct
        Assert.NotEqual((SmallInts)(byte)0, (SmallInts)(sbyte)0);
        Assert.NotEqual((SmallInts)(short)0, (SmallInts)(ushort)0);
        Assert.NotEqual((SmallInts)0u, (SmallInts)0ul);
    }
}
