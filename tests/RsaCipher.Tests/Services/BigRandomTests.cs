using System.Numerics;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class BigRandomTests
{
    [Fact]
    public void Next_StaysInsideRange()
    {
        var random = new Random(1);

        for (int i = 0; i < 1000; i++)
        {
            BigInteger value = BigRandom.Next(random, 10, 20);

            Assert.InRange(value, 10, 19);
        }
    }

    [Fact]
    public void Next_ReachesEveryValueOfSmallRange()
    {
        var random = new Random(2);
        var seen = new HashSet<BigInteger>();

        for (int i = 0; i < 1000; i++)
        {
            seen.Add(BigRandom.Next(random, 10, 20));
        }

        Assert.Equal(10, seen.Count);
    }

    [Fact]
    public void Next_WorksWithHugeRange()
    {
        BigInteger min = BigInteger.Pow(10, 49);
        BigInteger max = BigInteger.Pow(10, 50);
        var random = new Random(3);
        var values = new HashSet<BigInteger>();

        for (int i = 0; i < 200; i++)
        {
            BigInteger value = BigRandom.Next(random, min, max);

            Assert.True(value >= min && value < max);
            values.Add(value);
        }

        Assert.Equal(200, values.Count);    // kolízia pri 50 cifrách je prakticky vylúčená
    }

    [Fact]
    public void Next_SameSeed_GivesSameSequence()
    {
        var first = new Random(7);
        var second = new Random(7);

        for (int i = 0; i < 20; i++)
        {
            Assert.Equal(BigRandom.Next(first, 0, BigInteger.Pow(10, 30)), BigRandom.Next(second, 0, BigInteger.Pow(10, 30)));
        }
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(6, 5)]
    public void Next_EmptyRange_Throws(int min, int max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => BigRandom.Next(new Random(1), min, max));
    }
}
