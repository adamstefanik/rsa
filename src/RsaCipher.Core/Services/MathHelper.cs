using System.Numerics;

namespace RsaCipher.Core.Services;

/// <summary>Pomocné výpočty s veľkými číslami: najväčší spoločný deliteľ a inverzné číslo modulo m.</summary>
public static class MathHelper
{
    /// <summary>Euklidov algoritmus. Výsledok nie je záporný, znamienka vstupov sa ignorujú.</summary>
    public static BigInteger Gcd(BigInteger a, BigInteger b)
    {
        a = BigInteger.Abs(a);
        b = BigInteger.Abs(b);

        while (b != 0)
        {
            (a, b) = (b, a % b);
        }
        return a;
    }

    /// <summary>
    /// Nájde x, pre ktoré platí a * x ≡ 1 (mod modulus), rozšíreným Euklidovým algoritmom.
    /// V RSA takto vznikne súkromný exponent d = e^-1 mod φ(n).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Modulus je menší než 2.</exception>
    /// <exception cref="ArgumentException">Čísla a a modulus nie sú nesúdeliteľné, inverz neexistuje.</exception>
    public static BigInteger ModInverse(BigInteger a, BigInteger modulus)
    {
        if (modulus < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(modulus), "Modulus must be at least 2.");
        }

        // Invariant cyklu: oldR ≡ oldS * a a r ≡ s * a (mod modulus).
        // Keď r klesne na 0, oldR je gcd(a, modulus) a oldS je hľadaný koeficient.
        BigInteger oldR = Reduce(a, modulus);
        BigInteger r = modulus;
        BigInteger oldS = 1;
        BigInteger s = 0;

        while (r != 0)
        {
            BigInteger quotient = oldR / r;
            (oldR, r) = (r, oldR - quotient * r);
            (oldS, s) = (s, oldS - quotient * s);
        }

        if (oldR != 1)
        {
            throw new ArgumentException($"{a} has no inverse modulo {modulus}, because gcd({a}, {modulus}) = {oldR}.", nameof(a));
        }
        return Reduce(oldS, modulus);
    }

    // Zvyšok po delení do rozsahu 0..modulus-1 (operátor % vie vrátiť aj záporný zvyšok).
    private static BigInteger Reduce(BigInteger value, BigInteger modulus)
    {
        return ((value % modulus) + modulus) % modulus;
    }
}
