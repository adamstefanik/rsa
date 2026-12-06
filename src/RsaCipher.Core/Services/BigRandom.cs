using System.Numerics;

namespace RsaCipher.Core.Services;

/// <summary>Náhodné veľké čísla. <see cref="Random"/> vie losovať iba čísla do rozsahu long.</summary>
public static class BigRandom
{
    /// <summary>Vráti náhodné číslo z rozsahu minInclusive až maxExclusive - 1.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Rozsah neobsahuje žiadne číslo.</exception>
    public static BigInteger Next(Random random, BigInteger minInclusive, BigInteger maxExclusive)
    {
        if (maxExclusive <= minInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "The range must contain at least one number.");
        }

        BigInteger range = maxExclusive - minInclusive;

        // Osem bajtov navyše zmenší nerovnomernosť po delení zvyškom na zanedbateľnú mieru.
        int byteCount = range.GetByteCount(isUnsigned: true) + 8;

        // Posledný bajt zostane 0, aby sa náhodné bajty prečítali ako kladné číslo.
        byte[] buffer = new byte[byteCount + 1];
        random.NextBytes(buffer.AsSpan(0, byteCount));

        return minInclusive + new BigInteger(buffer) % range;
    }
}
