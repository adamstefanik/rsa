using System.Numerics;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class MathHelperTests
{
    [Theory]
    [InlineData(48, 18, 6)]
    [InlineData(17, 3120, 1)]
    [InlineData(0, 5, 5)]
    [InlineData(5, 0, 5)]
    [InlineData(0, 0, 0)]
    [InlineData(-12, 18, 6)]     // znamienka sa ignorujú
    [InlineData(12, -18, 6)]
    public void Gcd_ReturnsGreatestCommonDivisor(int a, int b, int expected)
    {
        Assert.Equal(new BigInteger(expected), MathHelper.Gcd(a, b));
    }

    [Fact]
    public void Gcd_WorksBeyondLongRange()
    {
        BigInteger common = BigInteger.Parse("123456789012345678901234567890");

        Assert.Equal(common, MathHelper.Gcd(common * 7, common * 11));
    }

    [Theory]
    [InlineData(17, 3120, 2753)]    // učebnicový príklad: 17 * 2753 = 15 * 3120 + 1
    [InlineData(3, 11, 4)]
    [InlineData(7, 26, 15)]
    [InlineData(1, 5, 1)]
    [InlineData(-3, 11, 7)]         // záporné a sa najprv zmení na 8
    [InlineData(14, 11, 4)]         // a väčšie než modulus sa najprv zmení na 3
    public void ModInverse_ReturnsInverse(int a, int modulus, int expected)
    {
        Assert.Equal(new BigInteger(expected), MathHelper.ModInverse(a, modulus));
    }

    [Theory]
    [InlineData(6, 9)]
    [InlineData(2, 4)]
    [InlineData(0, 7)]
    [InlineData(26, 26)]
    public void ModInverse_NotCoprime_Throws(int a, int modulus)
    {
        Assert.Throws<ArgumentException>(() => MathHelper.ModInverse(a, modulus));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-5)]
    public void ModInverse_ModulusBelowTwo_Throws(int modulus)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => MathHelper.ModInverse(3, modulus));
    }

    [Theory]
    [InlineData(26)]
    [InlineData(36)]
    [InlineData(3120)]
    public void ModInverse_ProductWithInverseIsOne_ForEveryCoprimeResidue(int modulus)
    {
        for (int a = 1; a < modulus; a++)
        {
            if (MathHelper.Gcd(a, modulus) != 1)
            {
                continue;
            }

            BigInteger inverse = MathHelper.ModInverse(a, modulus);

            Assert.True(inverse > 0 && inverse < modulus, $"a = {a}");
            Assert.Equal(BigInteger.One, a * inverse % modulus);
        }
    }

    [Fact]
    public void ModInverse_WorksWithHugeModulus()
    {
        // 2^61 - 1 a 2^89 - 1 sú Mersennove prvočísla, 65537 s ich φ nemá spoločný deliteľ.
        BigInteger p = (BigInteger.One << 61) - 1;
        BigInteger q = (BigInteger.One << 89) - 1;
        BigInteger phi = (p - 1) * (q - 1);

        BigInteger inverse = MathHelper.ModInverse(65537, phi);

        Assert.Equal(BigInteger.One, 65537 * inverse % phi);
    }
}
