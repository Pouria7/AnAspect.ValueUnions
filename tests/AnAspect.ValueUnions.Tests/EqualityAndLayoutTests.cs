using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions.Tests;

public class EqualityAndLayoutTests
{
    [Fact]
    public void StructSizes_MatchExpectedLayouts()
    {
        Assert.Equal(8, Unsafe.SizeOf<IntOrBool>());
        Assert.Equal(8, Unsafe.SizeOf<NumericValue>());
        Assert.Equal(16, Unsafe.SizeOf<IntOrString>());

        // Built-in C# 15 unions store a single object? reference (8 bytes on 64-bit),
        // excluding the 24-byte heap box for every value-type instance.
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinIntOrBool>());
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinNumericValue>());
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinIntOrString>());
    }

    [Fact]
    public void ValueOnlyUnions_SatisfyUnmanagedConstraint()
    {
        Assert.Equal(8, SizeOfUnmanaged<IntOrBool>());
        Assert.Equal(8, SizeOfUnmanaged<NumericValue>());
    }

    private static int SizeOfUnmanaged<T>() where T : unmanaged => Unsafe.SizeOf<T>();

    [Fact]
    public void NumericValue_SignedZero_IsEqualAndHasSameHashCode()
    {
        float posZero = 0.0f;
        float negZero = -0.0f;

        Assert.NotEqual(
            BitConverter.SingleToUInt32Bits(posZero),
            BitConverter.SingleToUInt32Bits(negZero));

        NumericValue a = posZero;
        NumericValue b = negZero;

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void NumericValue_NaN_IsEqualAcrossPayloadsAndHasSameHashCode()
    {
        float canonicalNaN = float.NaN;
        float payloadNaN = BitConverter.UInt32BitsToSingle(0x7FC0_0001u);

        Assert.True(float.IsNaN(payloadNaN));
        Assert.NotEqual(
            BitConverter.SingleToUInt32Bits(canonicalNaN),
            BitConverter.SingleToUInt32Bits(payloadNaN));

        NumericValue a = canonicalNaN;
        NumericValue b = payloadNaN;

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.True(a.Equals((object)b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void DifferentTagsWithIdenticalBitPatterns_AreNotEqual()
    {
        // Bit pattern 1: int 1 vs bool true vs float subnormal (0x00000001)
        IntOrBool ibInt1 = 1;
        IntOrBool ibBoolTrue = true;
        Assert.NotEqual(ibInt1, ibBoolTrue);
        Assert.True(ibInt1 != ibBoolTrue);

        // Bit pattern 0: default vs int 0 vs bool false
        IntOrBool ibDefault = default;
        IntOrBool ibInt0 = 0;
        IntOrBool ibBoolFalse = false;
        Assert.NotEqual(ibDefault, ibInt0);
        Assert.NotEqual(ibDefault, ibBoolFalse);
        Assert.NotEqual(ibInt0, ibBoolFalse);

        // NumericValue bit pattern 1
        float subnormal1 = BitConverter.UInt32BitsToSingle(1u);
        NumericValue nvInt1 = 1;
        NumericValue nvBoolTrue = true;
        NumericValue nvFloat1 = subnormal1;
        Assert.NotEqual(nvInt1, nvBoolTrue);
        Assert.NotEqual(nvInt1, nvFloat1);
        Assert.NotEqual(nvBoolTrue, nvFloat1);

        // NumericValue bit pattern 0
        NumericValue nvDefault = default;
        NumericValue nvInt0 = 0;
        NumericValue nvBoolFalse = false;
        NumericValue nvFloat0 = 0.0f;
        Assert.NotEqual(nvDefault, nvInt0);
        Assert.NotEqual(nvDefault, nvBoolFalse);
        Assert.NotEqual(nvDefault, nvFloat0);
        Assert.NotEqual(nvInt0, nvBoolFalse);
        Assert.NotEqual(nvInt0, nvFloat0);
        Assert.NotEqual(nvBoolFalse, nvFloat0);

        // IntOrString: default vs int 0
        IntOrString isDefault = default;
        IntOrString isInt0 = 0;
        Assert.NotEqual(isDefault, isInt0);
    }

    [Fact]
    public void IntOrString_OrdinalEqualityAndHashCode_WorkForEqualStrings()
    {
        string s1 = new("test-value".ToCharArray());
        string s2 = new("test-value".ToCharArray());
        Assert.False(ReferenceEquals(s1, s2));

        IntOrString a = s1;
        IntOrString b = s2;
        IntOrString c = "other";

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
    }
}
