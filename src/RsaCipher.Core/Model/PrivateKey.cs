using System.Numerics;

namespace RsaCipher.Core.Model;

/// <summary>Súkromný kľúč (n, d). Slúži na dešifrovanie.</summary>
public sealed record PrivateKey(BigInteger N, BigInteger D);
