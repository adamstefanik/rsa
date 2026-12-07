using System.Globalization;
using System.Numerics;

namespace RsaCipher.Core.Services;

/// <summary>Čítanie veľkých celých čísel zo vstupných polí.</summary>
public static class NumberParser
{
    /// <summary>
    /// Prečíta kladné celé číslo zapísané iba číslicami 0-9. Medzery a zalomenia riadkov sa ignorujú,
    /// aby sa dal vložiť kľúč zalomený na viac riadkov. Znamienko, bodka ani exponent nie sú povolené.
    /// </summary>
    public static bool TryParse(string? text, out BigInteger value)
    {
        value = BigInteger.Zero;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        string digits = string.Concat(text.Where(c => !char.IsWhiteSpace(c)));
        if (digits.Length == 0)
        {
            return false;
        }

        // NumberStyles.None pustí iba číslice, bez znamienka, medzier či exponentu.
        return BigInteger.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
