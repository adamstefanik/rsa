using System.Numerics;
using RsaCipher.Core.Services;
using RsaCipher.Tests.Helpers;

namespace RsaCipher.Tests.Services;

public class PrimeGeneratorTests
{
    [Theory]
    [InlineData("2")]
    [InlineData("3")]
    [InlineData("5")]
    [InlineData("97")]
    [InlineData("101")]
    [InlineData("7919")]
    [InlineData("65537")]
    [InlineData("2147483647")]                                  // 2^31 - 1
    [InlineData("2305843009213693951")]                         // 2^61 - 1
    [InlineData("618970019642690137449562111")]                 // 2^89 - 1
    [InlineData("170141183460469231731687303715884105727")]     // 2^127 - 1
    public void IsProbablePrime_RecognizesPrimes(string number)
    {
        Assert.True(PrimeGenerator.IsProbablePrime(BigInteger.Parse(number), new Random(1)));
    }

    [Theory]
    [InlineData("-7")]
    [InlineData("0")]
    [InlineData("1")]
    [InlineData("4")]
    [InlineData("9")]
    [InlineData("91")]
    [InlineData("561")]             // Carmichaelove čísla oklamú Fermatov test
    [InlineData("1105")]
    [InlineData("1729")]
    [InlineData("2465")]
    [InlineData("6601")]
    [InlineData("25326001")]        // 2251 * 11251, silné pseudoprvočíslo pri základoch 2, 3, 5
    [InlineData("3215031751")]      // silné pseudoprvočíslo pri základoch 2, 3, 5, 7
    public void IsProbablePrime_RejectsComposites(string number)
    {
        Assert.False(PrimeGenerator.IsProbablePrime(BigInteger.Parse(number), new Random(1)));
    }

    [Fact]
    public void IsProbablePrime_RejectsProductOfTwoLargePrimes()
    {
        BigInteger p = (BigInteger.One << 61) - 1;
        BigInteger q = (BigInteger.One << 89) - 1;

        Assert.False(PrimeGenerator.IsProbablePrime(p * q, new Random(2)));
        Assert.False(PrimeGenerator.IsProbablePrime(p * p, new Random(3)));
    }

    [Fact]
    public void IsProbablePrime_RejectsCarmichaelNumberWithLargeFactors()
    {
        // Chernick: ak sú 6k+1, 12k+1 a 18k+1 prvočísla, ich súčin je Carmichaelovo číslo.
        // Hľadá sa k s činiteľmi nad 1000, aby ich nezachytilo delenie malými prvočíslami.
        for (long k = 200; ; k++)
        {
            long a = 6 * k + 1;
            long b = 12 * k + 1;
            long c = 18 * k + 1;

            if (IsPrimeByTrialDivision(a) && IsPrimeByTrialDivision(b) && IsPrimeByTrialDivision(c))
            {
                BigInteger carmichael = (BigInteger)a * b * c;

                Assert.False(PrimeGenerator.IsProbablePrime(carmichael, new Random(8)));
                return;
            }
        }
    }

    [Fact]
    public void IsProbablePrime_AgreesWithSieveForNumbersBelowTwentyThousand()
    {
        const int limit = 20000;
        bool[] isPrime = new bool[limit];
        Array.Fill(isPrime, true);
        isPrime[0] = false;
        isPrime[1] = false;
        for (int i = 2; i * i < limit; i++)
        {
            if (!isPrime[i])
            {
                continue;
            }

            for (int j = i * i; j < limit; j += i)
            {
                isPrime[j] = false;
            }
        }

        var random = new Random(4);
        for (int n = 0; n < limit; n++)
        {
            Assert.True(isPrime[n] == PrimeGenerator.IsProbablePrime(n, random), $"n = {n}");
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    [InlineData(20)]
    [InlineData(50)]
    public void GeneratePrime_HasExactlyRequestedNumberOfDigits(int digits)
    {
        BigInteger prime = PrimeGenerator.GeneratePrime(digits, new Random(digits));

        Assert.Equal(digits, prime.ToString().Length);
        Assert.True(PrimeGenerator.IsProbablePrime(prime, new Random(99)));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    public void GeneratePrime_SmallResultsAreReallyPrime(int digits)
    {
        for (int seed = 0; seed < 50; seed++)
        {
            BigInteger prime = PrimeGenerator.GeneratePrime(digits, new Random(seed));

            Assert.True(IsPrimeByTrialDivision((long)prime), $"seed = {seed}, prime = {prime}");
        }
    }

    [Fact]
    public void GeneratePrime_SameSeed_GivesSamePrime()
    {
        Assert.Equal(
            PrimeGenerator.GeneratePrime(40, new Random(5)),
            PrimeGenerator.GeneratePrime(40, new Random(5)));
    }

    [Fact]
    public void GeneratePrime_DifferentSeeds_GiveDifferentPrimes()
    {
        Assert.NotEqual(
            PrimeGenerator.GeneratePrime(40, new Random(1)),
            PrimeGenerator.GeneratePrime(40, new Random(2)));
    }

    [Fact]
    public void GeneratePrime_ReportsProgress()
    {
        var progress = new ListProgress();

        PrimeGenerator.GeneratePrime(30, new Random(6), progress);

        Assert.NotEmpty(progress.Messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void GeneratePrime_DigitsBelowOne_Throws(int digits)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PrimeGenerator.GeneratePrime(digits, new Random(1)));
    }

    private static bool IsPrimeByTrialDivision(long n)
    {
        if (n < 2)
        {
            return false;
        }

        for (long divisor = 2; divisor * divisor <= n; divisor++)
        {
            if (n % divisor == 0)
            {
                return false;
            }
        }
        return true;
    }
}
