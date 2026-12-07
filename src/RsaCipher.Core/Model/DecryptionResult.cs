using System.Numerics;

namespace RsaCipher.Core.Model;

/// <summary>Výsledok dešifrovania spolu s medzivýpočtami, aby sa dali zobraziť.</summary>
/// <param name="Key">Súkromný kľúč, ktorým sa dešifrovalo.</param>
/// <param name="BitsPerChar">X: počet bitov jedného znaku.</param>
/// <param name="CipherBlocks">Zašifrované bloky c.</param>
/// <param name="PlainBlocks">Dešifrované bloky m = c^d mod n.</param>
/// <param name="Text">Text zložený zo všetkých blokov.</param>
public sealed record DecryptionResult(
    PrivateKey Key,
    int BitsPerChar,
    IReadOnlyList<BigInteger> CipherBlocks,
    IReadOnlyList<BigInteger> PlainBlocks,
    string Text);
