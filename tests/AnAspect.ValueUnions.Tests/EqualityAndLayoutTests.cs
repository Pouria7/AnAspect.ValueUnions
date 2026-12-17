using System.Numerics;
using System.Runtime.CompilerServices;

namespace AnAspect.ValueUnions.Tests;

public class EqualityAndLayoutTests
{
    [Fact]
    public void StructSizes_MatchExpectedLayouts()
    {
        Assert.Equal(8, Unsafe.SizeOf<IntOrBool>());
        Assert.Equal(8, Unsafe.SizeOf<NumericValue>());
        Assert.Equal(8, Unsafe.SizeOf<ExplicitNumericValue>());
        Assert.Equal(16, Unsafe.SizeOf<IntOrString>());
        Assert.Equal(16, Unsafe.SizeOf<VectorValue>());
        Assert.Equal(16, Unsafe.SizeOf<ExplicitVectorValue>());

        // Built-in C# 15 unions store a single object? reference (8 bytes on 64-bit),
        // excluding the heap box for every value-type instance.
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinIntOrBool>());
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinNumericValue>());
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinIntOrString>());
        Assert.Equal(IntPtr.Size, Unsafe.SizeOf<BuiltinVectorValue>());
    }

    [Fact]
    public void ValueOnlyUnions_SatisfyUnmanagedConstraint()
    {
        Assert.Equal(8, SizeOfUnmanaged<IntOrBool>());
        Assert.Equal(8, SizeOfUnmanaged<NumericValue>());
        Assert.Equal(8, SizeOfUnmanaged<ExplicitNumericValue>());
        Assert.Equal(16, SizeOfUnmanaged<VectorValue>());
        Assert.Equal(16, SizeOfUnmanaged<ExplicitVectorValue>());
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

    [Fact]
    public void ExplicitNumericValue_SignedZeroAndNaN_MatchFloatEqualityAndHashCode()
    {
        float posZero = 0.0f;
        float negZero = -0.0f;
        float canonicalNaN = float.NaN;
        float payloadNaN = BitConverter.UInt32BitsToSingle(0x7FC0_0001u);

        ExplicitNumericValue pz = posZero;
        ExplicitNumericValue nz = negZero;
        Assert.True(pz.Equals(nz));
        Assert.True(pz == nz);
        Assert.False(pz != nz);
        Assert.Equal(pz.GetHashCode(), nz.GetHashCode());

        ExplicitNumericValue n1 = canonicalNaN;
        ExplicitNumericValue n2 = payloadNaN;
        Assert.True(n1.Equals(n2));
        Assert.Equal(n1.GetHashCode(), n2.GetHashCode());
    }

    [Fact]
    public void VectorUnions_EqualityAndHashCode_WorkForScalarsAndVectors()
    {
        VectorValue v1 = new Vector3(1.5f, 0.0f, -3.25f);
        VectorValue v2 = new Vector3(1.5f, -0.0f, -3.25f);
        VectorValue v3 = new Vector3(1.5f, 2.0f, -3.25f);

        Assert.True(v1.Equals(v2));
        Assert.True(v1 == v2);
        Assert.Equal(v1.GetHashCode(), v2.GetHashCode());
        Assert.NotEqual(v1, v3);

        ExplicitVectorValue ev1 = new Vector3(1.5f, 0.0f, -3.25f);
        ExplicitVectorValue ev2 = new Vector3(1.5f, -0.0f, -3.25f);
        ExplicitVectorValue ev3 = new Vector3(1.5f, 2.0f, -3.25f);

        Assert.True(ev1.Equals(ev2));
        Assert.True(ev1 == ev2);
        Assert.Equal(ev1.GetHashCode(), ev2.GetHashCode());
        Assert.NotEqual(ev1, ev3);

        // Different tags with identical zero bit patterns must not compare equal.
        Assert.NotEqual((VectorValue)0, (VectorValue)false);
        Assert.NotEqual((VectorValue)0, (VectorValue)0.0f);
        Assert.NotEqual((VectorValue)0.0f, (VectorValue)Vector3.Zero);
        Assert.NotEqual(default(VectorValue), (VectorValue)0);

        Assert.NotEqual((ExplicitVectorValue)0, (ExplicitVectorValue)false);
        Assert.NotEqual((ExplicitVectorValue)0, (ExplicitVectorValue)0.0f);
        Assert.NotEqual((ExplicitVectorValue)0.0f, (ExplicitVectorValue)Vector3.Zero);
        Assert.NotEqual(default(ExplicitVectorValue), (ExplicitVectorValue)0);

        Assert.NotEqual((ExplicitNumericValue)0, (ExplicitNumericValue)false);
        Assert.NotEqual((ExplicitNumericValue)0, (ExplicitNumericValue)0.0f);
        Assert.NotEqual(default(ExplicitNumericValue), (ExplicitNumericValue)0);
    }
}
