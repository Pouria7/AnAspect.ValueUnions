using System.Runtime.CompilerServices;
using AnAspect.ValueUnions.Generated;

namespace ValueUnions.Generator.Tests;

public class ReferenceTierBehaviorTests
{
    private sealed class NamedItem(string name) : INamed
    {
        public string Name { get; } = name;
    }

    [Fact]
    public void StringOrUri_LayoutConversionsEqualityAndNullHandling()
    {
        Assert.Equal(16, Unsafe.SizeOf<StringOrUri>());

        StringOrUri s = "https://example.com";
        StringOrUri u1 = new Uri("https://example.com/a");
        StringOrUri u2 = new Uri("https://example.com/a");
        StringOrUri nullUri = new((Uri)null!);
        StringOrUri empty = default;

        Assert.True(s.HasValue);
        Assert.True(s.TryGetValue(out string? sv) && sv == "https://example.com");
        Assert.False(s.TryGetValue(out Uri? _));

        Assert.True(u1.HasValue);
        Assert.True(u1.TryGetValue(out Uri? uv) && uv == (Uri?)u2.Value);
        Assert.Equal(u1, u2);
        Assert.Equal(u1.GetHashCode(), u2.GetHashCode());
        Assert.Equal("https://example.com/a", u1.ToString());

        Assert.False(nullUri.HasValue);
        Assert.Null(nullUri.Value);
        Assert.True(nullUri is null);
        Assert.Equal(empty, nullUri);

        string formatted = u1 switch
        {
            string str => $"str:{str}",
            Uri uri => $"uri:{uri.AbsolutePath}",
        };
        Assert.Equal("uri:/a", formatted);
    }

    [Fact]
    public void MixedValueAndRef_ArrayAndFloatAndString_ZeroAllocation()
    {
        Assert.Equal(16, Unsafe.SizeOf<MixedValueAndRef>());

        int[] arr = [10, 20, 30];
        MixedValueAndRef uArr = arr;
        MixedValueAndRef uNullArr = new((int[])null!);
        MixedValueAndRef uNegZero = -0.0f;
        MixedValueAndRef uPosZero = 0.0f;

        Assert.True(uArr.TryGetValue(out int[]? extracted) && ReferenceEquals(arr, extracted));
        Assert.False(uNullArr.HasValue);
        Assert.True(uNullArr is null);
        Assert.Equal(uPosZero, uNegZero);
        Assert.Equal(uPosZero.GetHashCode(), uNegZero.GetHashCode());

        string formatted = uArr switch
        {
            int i => $"int:{i}",
            float f => $"float:{f}",
            string s => $"str:{s}",
            int[] a => $"arr:{a.Length}",
        };
        Assert.Equal("arr:3", formatted);

        _ = RunMixedLoop(100, arr);
        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = RunMixedLoop(1_000_000, arr);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(sum != 0);
        Assert.Equal(0, allocated);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static double RunMixedLoop(int count, int[] arr)
    {
        const string sample = "abc";
        double acc = 0;
        for (int i = 0; i < count; i++)
        {
            MixedValueAndRef u = (i & 3) switch
            {
                0 => i,
                1 => i * 0.5f,
                2 => sample,
                _ => arr,
            };
            acc += u switch
            {
                int v => v,
                float f => f,
                string s => s.Length,
                int[] a => a.Length,
            };
        }
        return acc;
    }

    [Fact]
    public void IntOrNamed_InterfaceCase_WorksAndHandlesNull()
    {
        Assert.Equal(16, Unsafe.SizeOf<IntOrNamed>());

        INamed item = new NamedItem("alpha");
        IntOrNamed fromItem = new(item);
        IntOrNamed fromInt = 42;
        IntOrNamed fromNull = new((INamed)null!);

        Assert.True(fromItem.HasValue);
        Assert.True(fromItem.TryGetValue(out INamed? extracted) && ReferenceEquals(item, extracted));
        Assert.False(fromItem.TryGetValue(out int _));

        Assert.True(fromInt.TryGetValue(out int iv) && iv == 42);
        Assert.False(fromNull.HasValue);
        Assert.True(fromNull is null);

        string text = fromItem switch
        {
            int i => i.ToString(),
            INamed n => n.Name,
        };
        Assert.Equal("alpha", text);
    }
}
