using System.Numerics;
using RsaCipher.Core.Model;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class RsaCipherServiceTests
{
    // Učebnicový príklad: p = 61, q = 53, n = 3233, φ(n) = 3120, e = 17, d = 2753.
    private static readonly PublicKey TextbookPublic = new(3233, 17);
    private static readonly PrivateKey TextbookPrivate = new(3233, 2753);

    private static BigInteger[] Blocks(params long[] values) => values.Select(value => new BigInteger(value)).ToArray();

    [Fact]
    public void EncryptBlocks_TextbookExample()
    {
        Assert.Equal(Blocks(2790), RsaCipherService.EncryptBlocks(Blocks(65), TextbookPublic).ToArray());
    }

    [Fact]
    public void EncryptBlocks_EncryptsEveryBlockSeparately()
    {
        var cipher = RsaCipherService.EncryptBlocks(Blocks(65, 66, 67), TextbookPublic);

        Assert.Equal(Blocks(2790, 524, 641), cipher.ToArray());
    }

    [Fact]
    public void DecryptBlocks_TextbookExample()
    {
        Assert.Equal(Blocks(65), RsaCipherService.DecryptBlocks(Blocks(2790), TextbookPrivate).ToArray());
    }

    [Fact]
    public void DecryptBlocks_DecryptsEveryBlockSeparately()
    {
        var plain = RsaCipherService.DecryptBlocks(Blocks(2790, 524, 641), TextbookPrivate);

        Assert.Equal(Blocks(65, 66, 67), plain.ToArray());
    }

    [Fact]
    public void DecryptBlocks_UndoesEncryptBlocks_ForEveryNumberBelowModulus()
    {
        BigInteger[] everything = Enumerable.Range(0, 3233).Select(value => new BigInteger(value)).ToArray();

        var cipher = RsaCipherService.EncryptBlocks(everything, TextbookPublic);

        Assert.Equal(everything, RsaCipherService.DecryptBlocks(cipher, TextbookPrivate).ToArray());
    }

    [Fact]
    public void EncryptAndDecryptBlocks_EmptyInput_GivesEmptyOutput()
    {
        Assert.Empty(RsaCipherService.EncryptBlocks(Array.Empty<BigInteger>(), TextbookPublic));
        Assert.Empty(RsaCipherService.DecryptBlocks(Array.Empty<BigInteger>(), TextbookPrivate));
    }

    [Theory]
    [InlineData(3233)]
    [InlineData(4000)]
    public void EncryptBlocks_BlockNotBelowModulus_Throws(long block)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            RsaCipherService.EncryptBlocks(Blocks(65, block), TextbookPublic));

        Assert.Contains("Block 2", exception.Message);
    }

    [Fact]
    public void EncryptBlocks_NegativeBlock_Throws()
    {
        Assert.Throws<ArgumentException>(() => RsaCipherService.EncryptBlocks(Blocks(-1), TextbookPublic));
    }

    [Theory]
    [InlineData(3233)]
    [InlineData(9999)]
    public void DecryptBlocks_BlockNotBelowModulus_Throws(long block)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            RsaCipherService.DecryptBlocks(Blocks(block), TextbookPrivate));

        Assert.Contains("Block 1", exception.Message);
    }

    [Fact]
    public void DecryptBlocks_NegativeBlock_Throws()
    {
        Assert.Throws<ArgumentException>(() => RsaCipherService.DecryptBlocks(Blocks(-5), TextbookPrivate));
    }

    [Theory]
    [InlineData(1, 17)]
    [InlineData(0, 17)]
    [InlineData(3233, 1)]
    [InlineData(3233, 0)]
    [InlineData(3233, 3233)]
    public void EncryptBlocks_InvalidPublicKey_Throws(int n, int e)
    {
        Assert.Throws<ArgumentException>(() => RsaCipherService.EncryptBlocks(Blocks(1), new PublicKey(n, e)));
    }

    [Theory]
    [InlineData(1, 2753)]
    [InlineData(0, 2753)]
    [InlineData(3233, 1)]
    [InlineData(3233, 0)]
    [InlineData(3233, 3233)]
    public void DecryptBlocks_InvalidPrivateKey_Throws(int n, int d)
    {
        Assert.Throws<ArgumentException>(() => RsaCipherService.DecryptBlocks(Blocks(1), new PrivateKey(n, d)));
    }

    [Fact]
    public void Encrypt_TextbookKey_EncryptsOneCharacterPerBlock()
    {
        EncryptionResult result = RsaCipherService.Encrypt("A", TextbookPublic, 7, 1);

        Assert.Equal("A", result.Text);
        Assert.Equal(7, result.BitsPerChar);
        Assert.Equal(1, result.CharsPerBlock);
        Assert.Equal(TextbookPublic, result.Key);
        Assert.Equal(Blocks(65), result.PlainBlocks.ToArray());
        Assert.Equal(Blocks(2790), result.CipherBlocks.ToArray());
    }

    [Fact]
    public void Encrypt_FiltersTextFirst()
    {
        // Á sa zmení na A a zalomenie riadku na medzeru (kód 32, ktorý sa zašifruje na 1992).
        EncryptionResult result = RsaCipherService.Encrypt("Á\n", TextbookPublic, 7, 1);

        Assert.Equal("A ", result.Text);
        Assert.Equal(Blocks(65, 32), result.PlainBlocks.ToArray());
        Assert.Equal(Blocks(2790, 1992), result.CipherBlocks.ToArray());
    }

    [Fact]
    public void Encrypt_BlockWiderThanModulus_Throws()
    {
        // n má 12 bitov, dva znaky po 7 bitoch majú 14 bitov.
        var exception = Assert.Throws<ArgumentException>(() => RsaCipherService.Encrypt("A", TextbookPublic, 7, 2));

        Assert.Contains("maximum Z for this n is 1", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("€")]      // po filtrovaní nezostane nič
    public void Encrypt_NothingToEncrypt_GivesNoBlocks(string? text)
    {
        EncryptionResult result = RsaCipherService.Encrypt(text, TextbookPublic, 7, 1);

        Assert.Equal("", result.Text);
        Assert.Empty(result.PlainBlocks);
        Assert.Empty(result.CipherBlocks);
    }

    [Fact]
    public void Decrypt_TextbookKey_RestoresCharacter()
    {
        DecryptionResult result = RsaCipherService.Decrypt(Blocks(2790), TextbookPrivate, 7);

        Assert.Equal("A", result.Text);
        Assert.Equal(7, result.BitsPerChar);
        Assert.Equal(TextbookPrivate, result.Key);
        Assert.Equal(Blocks(2790), result.CipherBlocks.ToArray());
        Assert.Equal(Blocks(65), result.PlainBlocks.ToArray());
    }

    [Fact]
    public void Decrypt_WrongKey_ThrowsBecauseBlockIsNotAscii()
    {
        // S d = 2754 vyjde z bloku 2790 číslo 302, ktoré sa nedá rozdeliť na znaky ASCII.
        Assert.Throws<ArgumentException>(() =>
            RsaCipherService.Decrypt(Blocks(2790), new PrivateKey(3233, 2754), 7));
    }
}
