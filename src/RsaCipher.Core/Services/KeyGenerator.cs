using System.Numerics;
using RsaCipher.Core.Model;

namespace RsaCipher.Core.Services;

/// <summary>Generovanie páru kľúčov RSA podľa krokov zo zadania.</summary>
public static class KeyGenerator
{
    /// <summary>Najmenší počet cifier prvočísel, pri ktorom ešte vznikne použiteľné φ(n) a exponent e.</summary>
    public const int MinPrimeDigits = 2;

    /// <summary>Zvyčajný verejný exponent: prvočíslo 2^16 + 1, umocňovanie s ním je rýchle.</summary>
    public const int FermatExponent = 65537;

    /// <summary>
    /// 1. Dve rôzne náhodné prvočísla p a q s <paramref name="primeDigits"/> ciframi.
    /// 2. n = p * q.
    /// 3. φ(n) = (p - 1)(q - 1).
    /// 4. Exponent e, 1 &lt; e &lt; φ(n), nesúdeliteľný s φ(n).
    /// 5. d = e^-1 mod φ(n).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Počet cifier je menší než <see cref="MinPrimeDigits"/>.</exception>
    public static RsaKeyPair Generate(int primeDigits, Random random, IProgress<string>? progress = null)
    {
        if (primeDigits < MinPrimeDigits)
        {
            throw new ArgumentOutOfRangeException(nameof(primeDigits), $"Primes need at least {MinPrimeDigits} digits.");
        }

        progress?.Report($"Searching for prime p ({primeDigits} digits)...");
        BigInteger p = PrimeGenerator.GeneratePrime(primeDigits, random, progress);

        // Pri malom počte cifier je prvočísel málo, preto sa q môže trafiť do p a musí sa vylosovať znova.
        progress?.Report($"Searching for prime q ({primeDigits} digits)...");
        BigInteger q;
        do
        {
            q = PrimeGenerator.GeneratePrime(primeDigits, random, progress);
        }
        while (q == p);

        BigInteger n = p * q;
        BigInteger phi = (p - 1) * (q - 1);

        BigInteger e = ChooseExponent(phi, random);
        BigInteger d = MathHelper.ModInverse(e, phi);

        return new RsaKeyPair(p, q, n, phi, e, d);
    }

    /// <summary>Vyberie e z rozsahu 1 &lt; e &lt; φ(n), ktoré je s φ(n) nesúdeliteľné (gcd = 1).</summary>
    /// <exception cref="ArgumentOutOfRangeException">φ(n) nie je väčšie než 2, také e neexistuje.</exception>
    public static BigInteger ChooseExponent(BigInteger phi, Random random)
    {
        if (phi <= 2)
        {
            throw new ArgumentOutOfRangeException(nameof(phi), "φ(n) must be greater than 2.");
        }

        if (FermatExponent < phi && MathHelper.Gcd(FermatExponent, phi) == 1)
        {
            return FermatExponent;
        }

        // Pre malé φ(n) alebo keď 65537 delí φ(n) sa losuje, kým e nie je nesúdeliteľné s φ(n).
        while (true)
        {
            BigInteger e = BigRandom.Next(random, 2, phi);
            if (MathHelper.Gcd(e, phi) == 1)
            {
                return e;
            }
        }
    }
}
