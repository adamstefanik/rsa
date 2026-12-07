using System.Numerics;

namespace RsaCipher.Core.Services;

/// <summary>Zápis blokov ako desiatkových čísel a ich čítanie späť.</summary>
public static class BlockFormatter
{
    private static readonly char[] Separators = { ' ', '\t', '\r', '\n', ',', ';' };

    /// <summary>Každý blok na samostatný riadok, aby bolo vidieť, kde jeden blok končí.</summary>
    public static string Format(IReadOnlyList<BigInteger> blocks)
    {
        return string.Join(Environment.NewLine, blocks);
    }

    /// <summary>Prečíta bloky oddelené medzerou, zalomením riadku, čiarkou alebo bodkočiarkou.</summary>
    /// <exception cref="FormatException">Niektorý údaj nie je kladné celé číslo.</exception>
    public static IReadOnlyList<BigInteger> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<BigInteger>();
        }

        var blocks = new List<BigInteger>();
        foreach (string token in text.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (!NumberParser.TryParse(token, out BigInteger block))
            {
                throw new FormatException($"\"{token}\" is not a block number. Use whole numbers separated by spaces or new lines.");
            }
            blocks.Add(block);
        }
        return blocks;
    }
}
