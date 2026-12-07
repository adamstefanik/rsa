using System.Numerics;
using RsaCipher.Core.Model;

namespace RsaCipher.Core.Services;

/// <summary>
/// Šifrovanie a dešifrovanie RSA po blokoch. <see cref="EncryptBlocks"/> a <see cref="DecryptBlocks"/>
/// sú na sebe nezávislé, zdieľajú iba kontrolu vstupu.
/// </summary>
public static class RsaCipherService
{
    /// <summary>Funkcia 3 zo zadania: c = m^e mod n pre každý blok m.</summary>
    /// <exception cref="ArgumentException">Kľúč je neplatný alebo blok nie je v rozsahu 0 až n - 1.</exception>
    public static IReadOnlyList<BigInteger> EncryptBlocks(IReadOnlyList<BigInteger> plainBlocks, PublicKey key)
    {
        ArgumentNullException.ThrowIfNull(plainBlocks);
        ArgumentNullException.ThrowIfNull(key);
        CheckKey(key.N, key.E, "e");

        var cipherBlocks = new List<BigInteger>(plainBlocks.Count);
        for (int index = 0; index < plainBlocks.Count; index++)
        {
            CheckBlock(plainBlocks[index], key.N, index);
            cipherBlocks.Add(BigInteger.ModPow(plainBlocks[index], key.E, key.N));
        }
        return cipherBlocks;
    }

    /// <summary>Funkcia 4 zo zadania: m = c^d mod n pre každý zašifrovaný blok c.</summary>
    /// <exception cref="ArgumentException">Kľúč je neplatný alebo blok nie je v rozsahu 0 až n - 1.</exception>
    public static IReadOnlyList<BigInteger> DecryptBlocks(IReadOnlyList<BigInteger> cipherBlocks, PrivateKey key)
    {
        ArgumentNullException.ThrowIfNull(cipherBlocks);
        ArgumentNullException.ThrowIfNull(key);
        CheckKey(key.N, key.D, "d");

        var plainBlocks = new List<BigInteger>(cipherBlocks.Count);
        for (int index = 0; index < cipherBlocks.Count; index++)
        {
            CheckBlock(cipherBlocks[index], key.N, index);
            plainBlocks.Add(BigInteger.ModPow(cipherBlocks[index], key.D, key.N));
        }
        return plainBlocks;
    }

    /// <summary>
    /// Celé šifrovanie textu: filter, prevod na bloky (funkcia 2) a šifrovanie blokov (funkcia 3).
    /// Výsledok nesie aj medzivýpočty na zobrazenie.
    /// </summary>
    /// <exception cref="ArgumentException">Blok Z * X bitov sa nezmestí pod n alebo je kľúč neplatný.</exception>
    public static EncryptionResult Encrypt(string? text, PublicKey key, int bitsPerChar, int charsPerBlock)
    {
        ArgumentNullException.ThrowIfNull(key);

        // Blok väčší než n by sa po umocnení zmenšil a nedal by sa jednoznačne dešifrovať.
        int maxCharsPerBlock = TextEncoder.MaxCharsPerBlock(key.N, bitsPerChar);
        if (charsPerBlock > maxCharsPerBlock)
        {
            throw new ArgumentException(
                $"A block of Z x X = {(long)charsPerBlock * bitsPerChar} bits does not fit below n ({key.N.GetBitLength()} bits). " +
                $"The maximum Z for this n is {maxCharsPerBlock}.");
        }

        string filteredText = TextFilter.Filter(text);
        IReadOnlyList<BigInteger> plainBlocks = TextEncoder.TextToBlocks(filteredText, bitsPerChar, charsPerBlock);
        IReadOnlyList<BigInteger> cipherBlocks = EncryptBlocks(plainBlocks, key);

        return new EncryptionResult(filteredText, bitsPerChar, charsPerBlock, key, plainBlocks, cipherBlocks);
    }

    /// <summary>
    /// Celé dešifrovanie: dešifrovanie blokov (funkcia 4) a prevod čísel späť na text (funkcia 5).
    /// Výsledok nesie aj medzivýpočty na zobrazenie.
    /// </summary>
    /// <exception cref="ArgumentException">Kľúč je neplatný, blok je mimo rozsahu alebo sa nedá previesť na text (zlý kľúč alebo zlé X).</exception>
    public static DecryptionResult Decrypt(IReadOnlyList<BigInteger> cipherBlocks, PrivateKey key, int bitsPerChar)
    {
        IReadOnlyList<BigInteger> plainBlocks = DecryptBlocks(cipherBlocks, key);
        string text = TextEncoder.BlocksToText(plainBlocks, bitsPerChar);

        return new DecryptionResult(key, bitsPerChar, cipherBlocks, plainBlocks, text);
    }

    private static void CheckKey(BigInteger n, BigInteger exponent, string exponentName)
    {
        if (n < 2 || exponent <= 1 || exponent >= n)
        {
            throw new ArgumentException($"The key must satisfy n > 1 and 1 < {exponentName} < n.");
        }
    }

    private static void CheckBlock(BigInteger block, BigInteger n, int index)
    {
        if (block.Sign < 0 || block >= n)
        {
            throw new ArgumentException($"Block {index + 1} must be a non-negative number smaller than n.");
        }
    }
}
