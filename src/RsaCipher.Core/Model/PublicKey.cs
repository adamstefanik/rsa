using System.Numerics;

namespace RsaCipher.Core.Model;

/// <summary>Verejný kľúč (n, e). Slúži na šifrovanie.</summary>
public sealed record PublicKey(BigInteger N, BigInteger E);
