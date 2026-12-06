using System.Numerics;
using System.Text;

namespace RsaCipher.Core.Services;

/// <summary>
/// Prevod textu na čísla a späť. Každý znak sa zapíše ako X-bitové číslo (X = bitsPerChar),
/// bity Z znakov sa spoja do jedného bloku a blok je jedno veľké číslo.
/// Celý text sa na jedno číslo previesť nedá, preto RSA pracuje po blokoch.
/// </summary>
public static class TextEncoder
{
    /// <summary>Najmenšie X, do ktorého sa zmestí každý znak ASCII 32 až 126 (kód 126 má 7 bitov).</summary>
    public const int MinBitsPerChar = 7;

    private const int FirstCode = TextFilter.FirstAllowed;
    private const int LastCode = TextFilter.LastAllowed;

    /// <summary>Funkcia 2 zo zadania: text na bloky po <paramref name="charsPerBlock"/> znakoch, každý blok je číslo.</summary>
    /// <exception cref="ArgumentException">Text obsahuje znak mimo ASCII 32 až 126. Najprv ho treba prejsť cez <see cref="TextFilter"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">X je menšie než 7 alebo blok nemá žiadny znak.</exception>
    public static IReadOnlyList<BigInteger> TextToBlocks(string text, int bitsPerChar, int charsPerBlock)
    {
        ArgumentNullException.ThrowIfNull(text);
        ValidateBitsPerChar(bitsPerChar);
        if (charsPerBlock < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(charsPerBlock), "A block needs at least one character.");
        }

        var blocks = new List<BigInteger>();

        for (int start = 0; start < text.Length; start += charsPerBlock)
        {
            int end = Math.Min(start + charsPerBlock, text.Length);
            BigInteger block = BigInteger.Zero;

            for (int i = start; i < end; i++)
            {
                int code = text[i];
                if (code < FirstCode || code > LastCode)
                {
                    throw new ArgumentException($"Character U+{code:X4} is not printable ASCII (32-126). Filter the text first.", nameof(text));
                }

                // Posun o X bitov doľava urobí miesto pre ďalší znak. Každý znak tak zaberie presne X bitov
                // aj s úvodnými nulami (napríklad medzera 100000 sa zapíše ako 00100000 pri X = 8).
                block = (block << bitsPerChar) | code;
            }
            blocks.Add(block);
        }
        return blocks;
    }

    /// <summary>Funkcia 5 zo zadania: bloky späť na text. Dĺžku posledného (kratšieho) bloku netreba poznať.</summary>
    /// <exception cref="ArgumentException">Blok je záporný alebo obsahuje kód mimo ASCII 32 až 126 (zlý kľúč alebo zlé X).</exception>
    public static string BlocksToText(IReadOnlyList<BigInteger> blocks, int bitsPerChar)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        ValidateBitsPerChar(bitsPerChar);

        BigInteger mask = (BigInteger.One << bitsPerChar) - 1;
        var result = new StringBuilder();

        for (int index = 0; index < blocks.Count; index++)
        {
            BigInteger block = blocks[index];
            if (block.Sign < 0)
            {
                throw new ArgumentException($"Block {index + 1} is negative.", nameof(blocks));
            }

            // Úvodné nuly sa pri prevode na číslo stratili. Dĺžka bitového zápisu sa zaokrúhli nahor
            // na násobok X a nuly sa tak vrátia. Prvý znak má vždy nenulový bit (kód je aspoň 32).
            long bitLength = block.GetBitLength();
            int charCount = (int)Math.Max(1L, (bitLength + bitsPerChar - 1) / bitsPerChar);

            for (int position = charCount - 1; position >= 0; position--)
            {
                BigInteger code = (block >> (position * bitsPerChar)) & mask;
                if (code < FirstCode || code > LastCode)
                {
                    throw new ArgumentException(
                        $"Block {index + 1} contains character code {code}, which is not printable ASCII (32-126). The key or X is probably wrong.",
                        nameof(blocks));
                }
                result.Append((char)(int)code);
            }
        }
        return result.ToString();
    }

    /// <summary>
    /// Najväčší počet znakov v bloku, pri ktorom je každý blok menší než n (inak by RSA nevedelo blok rozlíšiť).
    /// Blok má najviac Z*X bitov, takže je menší než 2^(Z*X). Ak Z*X nie je viac než bitová dĺžka n mínus 1,
    /// platí 2^(Z*X) &lt;= 2^(dĺžka - 1) &lt;= n.
    /// </summary>
    public static int MaxCharsPerBlock(BigInteger modulus, int bitsPerChar)
    {
        ValidateBitsPerChar(bitsPerChar);

        long bitLength = modulus.GetBitLength();
        return (int)Math.Max(0L, (bitLength - 1) / bitsPerChar);
    }

    private static void ValidateBitsPerChar(int bitsPerChar)
    {
        if (bitsPerChar < MinBitsPerChar)
        {
            throw new ArgumentOutOfRangeException(nameof(bitsPerChar), $"At least {MinBitsPerChar} bits per character are needed for ASCII.");
        }
    }
}
