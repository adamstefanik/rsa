using System.Numerics;
using RsaCipher.Core.Model;
using RsaCipher.Core.Services;
using RsaCipher.Tests.Helpers;

namespace RsaCipher.Tests.Services;

public class KeyGeneratorTests
{
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(10)]
    [InlineData(30)]
    [InlineData(60)]
    public void Generate_ReturnsConsistentKeyPair(int digits)
    {
        RsaKeyPair pair = KeyGenerator.Generate(digits, new Random(digits));

        Assert.Equal(digits, pair.P.ToString().Length);
        Assert.Equal(digits, pair.Q.ToString().Length);
        Assert.NotEqual(pair.P, pair.Q);
        Assert.Equal(pair.P * pair.Q, pair.N);
        Assert.Equal((pair.P - 1) * (pair.Q - 1), pair.Phi);
        Assert.True(pair.E > 1 && pair.E < pair.Phi);
        Assert.Equal(BigInteger.One, MathHelper.Gcd(pair.E, pair.Phi));
        Assert.True(pair.D > 1 && pair.D < pair.Phi);
        Assert.Equal(BigInteger.One, pair.E * pair.D % pair.Phi);
    }

    [Fact]
    public void Generate_PublicAndPrivateKeyShareModulus()
    {
        RsaKeyPair pair = KeyGenerator.Generate(10, new Random(5));

        Assert.Equal(new PublicKey(pair.N, pair.E), pair.PublicKey);
        Assert.Equal(new PrivateKey(pair.N, pair.D), pair.PrivateKey);
    }

    [Fact]
    public void Generate_KeysUndoEachOther()
    {
        RsaKeyPair pair = KeyGenerator.Generate(20, new Random(6));
        BigInteger message = 123456789;

        BigInteger cipher = BigInteger.ModPow(message, pair.E, pair.N);

        Assert.Equal(message, BigInteger.ModPow(cipher, pair.D, pair.N));
    }

    [Fact]
    public void Generate_SameSeed_GivesSameKeyPair()
    {
        Assert.Equal(
            KeyGenerator.Generate(25, new Random(11)),
            KeyGenerator.Generate(25, new Random(11)));
    }

    [Fact]
    public void Generate_DifferentSeeds_GiveDifferentKeyPairs()
    {
        Assert.NotEqual(
            KeyGenerator.Generate(25, new Random(1)),
            KeyGenerator.Generate(25, new Random(2)));
    }

    [Fact]
    public void Generate_TwoDigitPrimes_AlwaysGivesValidKeys()
    {
        // Dvojciferných prvočísel je len 21, preto sa p a q často zhodujú a musia sa vylosovať znova.
        for (int seed = 0; seed < 100; seed++)
        {
            RsaKeyPair pair = KeyGenerator.Generate(2, new Random(seed));

            Assert.NotEqual(pair.P, pair.Q);
            Assert.Equal(BigInteger.One, pair.E * pair.D % pair.Phi);
        }
    }

    [Fact]
    public void Generate_ReportsBothPrimes()
    {
        var progress = new ListProgress();

        KeyGenerator.Generate(15, new Random(3), progress);

        Assert.Contains(progress.Messages, message => message.Contains("prime p"));
        Assert.Contains(progress.Messages, message => message.Contains("prime q"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    [InlineData(-3)]
    public void Generate_TooFewDigits_Throws(int digits)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KeyGenerator.Generate(digits, new Random(1)));
    }

    [Fact]
    public void ChooseExponent_UsesFermatPrimeWhenItIsCoprime()
    {
        BigInteger phi = BigInteger.Pow(10, 20);

        Assert.Equal(new BigInteger(65537), KeyGenerator.ChooseExponent(phi, new Random(1)));
    }

    [Fact]
    public void ChooseExponent_PicksRandomCoprimeWhenFermatPrimeDividesPhi()
    {
        BigInteger phi = 65537 * 1000;

        BigInteger e = KeyGenerator.ChooseExponent(phi, new Random(2));

        Assert.NotEqual(new BigInteger(65537), e);
        Assert.True(e > 1 && e < phi);
        Assert.Equal(BigInteger.One, MathHelper.Gcd(e, phi));
    }

    [Fact]
    public void ChooseExponent_SmallPhi_StaysBelowPhi()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            BigInteger e = KeyGenerator.ChooseExponent(120, new Random(seed));

            Assert.True(e > 1 && e < 120, $"seed = {seed}, e = {e}");
            Assert.Equal(BigInteger.One, MathHelper.Gcd(e, 120));
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(1)]
    [InlineData(0)]
    public void ChooseExponent_PhiTooSmall_Throws(int phi)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => KeyGenerator.ChooseExponent(phi, new Random(1)));
    }
}
