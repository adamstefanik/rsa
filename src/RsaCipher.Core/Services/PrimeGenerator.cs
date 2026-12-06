using System.Numerics;

namespace RsaCipher.Core.Services;

/// <summary>Hľadanie veľkých prvočísel: delenie malými prvočíslami a Miller-Rabinov test.</summary>
public static class PrimeGenerator
{
    // Po koľkých otestovaných kandidátoch sa ohlási postup hľadania.
    private const int ProgressInterval = 25;

    // Delenie malými prvočíslami rýchlo vyradí väčšinu zložených čísel pred drahším Miller-Rabinovým testom.
    private static readonly int[] SmallPrimes = BuildSmallPrimes(1000);

    /// <summary>
    /// Miller-Rabinov test. Zložené číslo prejde jedným kolom s pravdepodobnosťou najviac 1/4,
    /// takže pri 20 kolách je šanca na omyl menšia než 4^-20.
    /// </summary>
    public static bool IsProbablePrime(BigInteger n, Random random, int rounds = 20)
    {
        if (n < 2)
        {
            return false;
        }

        foreach (int prime in SmallPrimes)
        {
            if (n == prime)
            {
                return true;
            }
            if (n % prime == 0)
            {
                return false;
            }
        }

        // n - 1 = 2^s * d, kde d je nepárne.
        BigInteger d = n - 1;
        int s = 0;
        while (d.IsEven)
        {
            d >>= 1;
            s++;
        }

        for (int round = 0; round < rounds; round++)
        {
            BigInteger a = BigRandom.Next(random, 2, n - 1);
            BigInteger x = BigInteger.ModPow(a, d, n);
            if (x == 1 || x == n - 1)
            {
                continue;
            }

            // Prvočíslo musí v rade x^2, x^4, ... niekedy dať n - 1, inak je a svedkom, že n je zložené.
            bool isWitness = true;
            for (int i = 1; i < s; i++)
            {
                x = BigInteger.ModPow(x, 2, n);
                if (x == n - 1)
                {
                    isWitness = false;
                    break;
                }
            }

            if (isWitness)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Vráti náhodné prvočíslo, ktoré má v desiatkovom zápise presne <paramref name="digits"/> cifier.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Počet cifier je menší než 1.</exception>
    public static BigInteger GeneratePrime(int digits, Random random, IProgress<string>? progress = null)
    {
        if (digits < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(digits), "A prime needs at least one digit.");
        }

        // Čísla s presne `digits` ciframi: 10^(digits-1) až 10^digits - 1.
        BigInteger min = BigInteger.Pow(10, digits - 1);
        BigInteger max = BigInteger.Pow(10, digits);

        for (int candidates = 1; ; candidates++)
        {
            // Nastavený najnižší bit robí kandidáta nepárnym, párne čísla (okrem 2) prvočísla nie sú.
            BigInteger candidate = BigRandom.Next(random, min, max) | 1;

            if (IsProbablePrime(candidate, random))
            {
                progress?.Report($"Found a prime with {digits} digits after {candidates} candidates.");
                return candidate;
            }

            if (candidates % ProgressInterval == 0)
            {
                progress?.Report($"Tested {candidates} candidates so far...");
            }
        }
    }

    private static int[] BuildSmallPrimes(int limit)
    {
        var primes = new List<int>();

        for (int candidate = 2; candidate < limit; candidate++)
        {
            // Stačí deliť prvočíslami do odmocniny kandidáta.
            if (primes.TakeWhile(prime => prime * prime <= candidate).All(prime => candidate % prime != 0))
            {
                primes.Add(candidate);
            }
        }
        return primes.ToArray();
    }
}
