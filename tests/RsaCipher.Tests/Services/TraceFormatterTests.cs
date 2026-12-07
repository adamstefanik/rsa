using System.Numerics;
using RsaCipher.Core.Model;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class TraceFormatterTests
{
    private static readonly RsaKeyPair Textbook = new(61, 53, 3233, 3120, 17, 2753);
    private static readonly PublicKey TextbookPublic = new(3233, 17);
    private static readonly PrivateKey TextbookPrivate = new(3233, 2753);

    [Fact]
    public void DescribeKeyPair_ListsEveryStepOfKeyGeneration()
    {
        string text = TraceFormatter.Describe(Textbook);

        Assert.Contains("p = 61", text);
        Assert.Contains("q = 53", text);
        Assert.Contains("n = p * q = 3233", text);
        Assert.Contains("φ(n) = (p - 1)(q - 1) = 3120", text);
        Assert.Contains("e = 17", text);
        Assert.Contains("gcd(e, φ(n)) = 1", text);
        Assert.Contains("d = e^-1 mod φ(n) = 2753", text);
        Assert.Contains("Check: e * d mod φ(n) = 1", text);
        Assert.Contains("Bit length of n: 12", text);
    }

    [Fact]
    public void DescribeKeyPair_ListsBothKeys()
    {
        string text = TraceFormatter.Describe(Textbook);

        Assert.Contains("Public key (n, e)", text);
        Assert.Contains("Private key (n, d)", text);
    }

    [Fact]
    public void DescribeEncryption_ShowsBitsAndModularPower()
    {
        EncryptionResult result = RsaCipherService.Encrypt("A", TextbookPublic, 7, 1);

        string text = TraceFormatter.Describe(result);

        Assert.Contains("Filtered text: A", text);
        Assert.Contains("Block 1", text);
        Assert.Contains("'A'  65  1000001", text);         // znak, kód a 7-bitový zápis
        Assert.Contains("m = 65", text);
        Assert.Contains("c = m^e mod n = 2790", text);
    }

    [Fact]
    public void DescribeEncryption_ListsEveryBlock()
    {
        EncryptionResult result = RsaCipherService.Encrypt("AB", TextbookPublic, 7, 1);

        string text = TraceFormatter.Describe(result);

        Assert.Contains("Block 1", text);
        Assert.Contains("Block 2", text);
        Assert.Contains("c = m^e mod n = 2790", text);
        Assert.Contains("c = m^e mod n = 524", text);
    }

    [Fact]
    public void DescribeEncryption_PadsCharacterBitsToX()
    {
        // Znak ' ' má kód 32 = 100000, pri X = 8 sa píše ako 00100000.
        var result = new EncryptionResult(" ", 8, 1, TextbookPublic, new BigInteger[] { 32 }, new BigInteger[] { 1992 });

        Assert.Contains("' '  32  00100000", TraceFormatter.Describe(result));
    }

    [Fact]
    public void DescribeDecryption_ShowsModularPowerAndCharacters()
    {
        DecryptionResult result = RsaCipherService.Decrypt(new BigInteger[] { 2790 }, TextbookPrivate, 7);

        string text = TraceFormatter.Describe(result);

        Assert.Contains("c = 2790", text);
        Assert.Contains("m = c^d mod n = 65", text);
        Assert.Contains("Binary: 1000001", text);
        Assert.Contains("Characters: 'A'", text);
        Assert.Contains("Text: A", text);
    }

    [Fact]
    public void DescribeDecryption_ShowsPaddingBackToWholeCharacters()
    {
        // Blok " Ab" pri X = 8 začína nulami (00100000), ktoré sa v čísle stratili a treba ich doplniť.
        var result = new DecryptionResult(TextbookPrivate, 8, new BigInteger[] { 5 }, new BigInteger[] { 2113890 }, " Ab");

        string text = TraceFormatter.Describe(result);

        Assert.Contains("Binary: " + Convert.ToString(2113890, 2), text);
        Assert.Contains("00100000 01000001 01100010", text);
        Assert.Contains("Characters: ' ' 'A' 'b'", text);
    }
}
