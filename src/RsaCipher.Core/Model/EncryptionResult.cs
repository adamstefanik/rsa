using System.Numerics;

namespace RsaCipher.Core.Model;

/// <summary>Výsledok šifrovania textu spolu s medzivýpočtami, aby sa dali zobraziť.</summary>
/// <param name="Text">Text po filtrovaní, teda to, čo sa naozaj zašifrovalo.</param>
/// <param name="BitsPerChar">X: počet bitov jedného znaku.</param>
/// <param name="CharsPerBlock">Z: počet znakov v jednom bloku.</param>
/// <param name="Key">Verejný kľúč, ktorým sa šifrovalo.</param>
/// <param name="PlainBlocks">Bloky textu ako čísla m.</param>
/// <param name="CipherBlocks">Zašifrované bloky c = m^e mod n.</param>
public sealed record EncryptionResult(
    string Text,
    int BitsPerChar,
    int CharsPerBlock,
    PublicKey Key,
    IReadOnlyList<BigInteger> PlainBlocks,
    IReadOnlyList<BigInteger> CipherBlocks);
