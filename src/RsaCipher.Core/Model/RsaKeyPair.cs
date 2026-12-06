using System.Numerics;

namespace RsaCipher.Core.Model;

/// <summary>Vygenerovaný pár kľúčov spolu s medzivýpočtami (p, q a φ(n)), aby sa dali zobraziť.</summary>
public sealed record RsaKeyPair(BigInteger P, BigInteger Q, BigInteger N, BigInteger Phi, BigInteger E, BigInteger D)
{
    public PublicKey PublicKey => new(N, E);

    public PrivateKey PrivateKey => new(N, D);
}
