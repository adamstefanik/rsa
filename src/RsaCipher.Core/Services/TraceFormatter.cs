using System.Numerics;
using RsaCipher.Core.Model;

namespace RsaCipher.Core.Services;

/// <summary>Zloží z výsledkov čitateľný výpis medzivýpočtov, ktorý zadanie vyžaduje zobraziť v okne.</summary>
public static class TraceFormatter
{
    /// <summary>Kroky generovania kľúčov a oba kľúče.</summary>
    public static string Describe(RsaKeyPair pair)
    {
        var lines = new List<string>
        {
            "Key generation",
            $"1. Random primes with {pair.P.ToString().Length} digits",
            $"   p = {pair.P}",
            $"   q = {pair.Q}",
            $"2. n = p * q = {pair.N}",
            $"3. φ(n) = (p - 1)(q - 1) = {pair.Phi}",
            $"4. e = {pair.E}   (1 < e < φ(n), gcd(e, φ(n)) = {MathHelper.Gcd(pair.E, pair.Phi)})",
            $"5. d = e^-1 mod φ(n) = {pair.D}",
            $"Check: e * d mod φ(n) = {pair.E * pair.D % pair.Phi}",
            "",
            "Public key (n, e):",
            $"   n = {pair.N}",
            $"   e = {pair.E}",
            "Private key (n, d):",
            $"   n = {pair.N}",
            $"   d = {pair.D}",
            "",
            $"Bit length of n: {pair.N.GetBitLength()}"
        };
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Pre každý blok znaky, ich kódy a bity, číslo m a zašifrované číslo c.</summary>
    public static string Describe(EncryptionResult result)
    {
        int bits = result.BitsPerChar;
        int blockSize = result.CharsPerBlock;

        var lines = new List<string>
        {
            "Encryption: c = m^e mod n",
            $"Filtered text: {result.Text}",
            $"X = {bits} bits per character, Z = {blockSize} characters per block, {result.PlainBlocks.Count} block(s)",
            $"n = {result.Key.N}",
            $"e = {result.Key.E}"
        };

        for (int index = 0; index < result.PlainBlocks.Count; index++)
        {
            int start = index * blockSize;
            string characters = result.Text.Substring(start, Math.Min(blockSize, result.Text.Length - start));

            lines.Add("");
            lines.Add($"Block {index + 1}: \"{characters}\"");
            foreach (char c in characters)
            {
                lines.Add($"   '{c}' {(int)c,3}  {CharacterBits(c, bits)}");
            }
            lines.Add($"   Bits: {string.Join(" ", characters.Select(c => CharacterBits(c, bits)))}");
            lines.Add($"   m = {result.PlainBlocks[index]}");
            lines.Add($"   c = m^e mod n = {result.CipherBlocks[index]}");
        }
        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>Pre každý blok číslo c, číslo m, jeho binárny zápis, doplnenie núl na násobok X a znaky.</summary>
    public static string Describe(DecryptionResult result)
    {
        int bits = result.BitsPerChar;

        var lines = new List<string>
        {
            "Decryption: m = c^d mod n",
            $"X = {bits} bits per character, {result.CipherBlocks.Count} block(s)",
            $"n = {result.Key.N}",
            $"d = {result.Key.D}"
        };

        int textPosition = 0;
        for (int index = 0; index < result.CipherBlocks.Count; index++)
        {
            BigInteger plain = result.PlainBlocks[index];
            string binary = ToBinary(plain);

            // Úvodné nuly sa v čísle stratili, zápis sa zľava doplní na násobok X a rozdelí na znaky.
            string padded = binary.PadLeft((binary.Length + bits - 1) / bits * bits, '0');
            string[] groups = Enumerable.Range(0, padded.Length / bits)
                .Select(group => padded.Substring(group * bits, bits))
                .ToArray();
            string characters = result.Text.Substring(textPosition, Math.Min(groups.Length, result.Text.Length - textPosition));
            textPosition += groups.Length;

            lines.Add("");
            lines.Add($"Block {index + 1}:");
            lines.Add($"   c = {result.CipherBlocks[index]}");
            lines.Add($"   m = c^d mod n = {plain}");
            lines.Add($"   Binary: {binary}");
            lines.Add($"   Padded to groups of X = {bits} bits: {string.Join(" ", groups)}");
            lines.Add($"   Characters: {string.Join(" ", characters.Select(c => $"'{c}'"))}");
        }

        lines.Add("");
        lines.Add($"Text: {result.Text}");
        return string.Join(Environment.NewLine, lines);
    }

    // Kód znaku v dvojkovej sústave doplnený nulami zľava na X bitov.
    private static string CharacterBits(char c, int bitsPerChar)
    {
        return Convert.ToString((int)c, 2).PadLeft(bitsPerChar, '0');
    }

    // Dvojkový zápis bez úvodných núl (nula sa zapíše ako "0").
    private static string ToBinary(BigInteger value)
    {
        string bits = string.Concat(value
            .ToByteArray(isUnsigned: true, isBigEndian: true)
            .Select(b => Convert.ToString(b, 2).PadLeft(8, '0')))
            .TrimStart('0');

        return bits.Length == 0 ? "0" : bits;
    }
}
