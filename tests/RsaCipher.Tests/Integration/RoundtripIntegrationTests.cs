using System.Numerics;
using RsaCipher.Core.Model;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Integration;

public class RoundtripIntegrationTests
{
    private static readonly string AllPrintableAscii = string.Concat(Enumerable.Range(32, 95).Select(code => (char)code));

    // Dlhý text, ktorý sa rozdelí na veľa blokov.
    private static readonly string LongText = string.Concat(Enumerable.Repeat("Ahoj Pepo, sejdeme se v 5 u mostu. ", 17));

    [Theory]
    [InlineData(3, 7, 1, "Ahoj")]                                                  // najmenší použiteľný modulus
    [InlineData(10, 7, 3, "Ahoj Pepo, sejdeme se v 5 u mostu.")]
    [InlineData(20, 8, 10, "Příliš žluťoučký kůň úpěl ďábelské ódy")]
    [InlineData(30, 7, 1, "Z")]                                                    // jeden znak, jeden blok
    [InlineData(30, 9, 7, "ABCDEFGHIJKLMN")]                                       // dĺžka je presný násobok Z
    [InlineData(50, 8, 10, "Ľúbozvučná slovenčina: áäčďéíĺľňóôŕšťúýž")]
    [InlineData(50, 8, 10, "aA bB cC")]                                            // veľkosť písmen sa zachová
    [InlineData(100, 8, 40, "Hello, World! (Test-123)...")]
    public void EncryptThenDecrypt_RestoresFilteredText(int digits, int bitsPerChar, int charsPerBlock, string text)
    {
        RsaKeyPair pair = KeyGenerator.Generate(digits, new Random(digits * 31 + bitsPerChar));

        EncryptionResult encrypted = RsaCipherService.Encrypt(text, pair.PublicKey, bitsPerChar, charsPerBlock);
        DecryptionResult decrypted = RsaCipherService.Decrypt(encrypted.CipherBlocks, pair.PrivateKey, bitsPerChar);

        Assert.Equal(TextFilter.Filter(text), decrypted.Text);
        Assert.Equal(encrypted.PlainBlocks, decrypted.PlainBlocks);
    }

    [Fact]
    public void EncryptThenDecrypt_AllPrintableAscii_WithWideCharacters()
    {
        RsaKeyPair pair = KeyGenerator.Generate(50, new Random(1));

        EncryptionResult encrypted = RsaCipherService.Encrypt(AllPrintableAscii, pair.PublicKey, 16, 5);
        DecryptionResult decrypted = RsaCipherService.Decrypt(encrypted.CipherBlocks, pair.PrivateKey, 16);

        Assert.Equal(AllPrintableAscii, decrypted.Text);
    }

    [Fact]
    public void EncryptThenDecrypt_LongTextSplitsIntoManyBlocks()
    {
        RsaKeyPair pair = KeyGenerator.Generate(60, new Random(2));

        EncryptionResult encrypted = RsaCipherService.Encrypt(LongText, pair.PublicKey, 8, 10);
        DecryptionResult decrypted = RsaCipherService.Decrypt(encrypted.CipherBlocks, pair.PrivateKey, 8);

        Assert.Equal((LongText.Length + 9) / 10, encrypted.CipherBlocks.Count);
        Assert.Equal(LongText, decrypted.Text);
    }

    [Fact]
    public void Encrypt_ChangesTheBlocks()
    {
        RsaKeyPair pair = KeyGenerator.Generate(40, new Random(3));

        EncryptionResult encrypted = RsaCipherService.Encrypt("Secret message", pair.PublicKey, 8, 7);

        Assert.NotEqual(encrypted.PlainBlocks, encrypted.CipherBlocks);
    }

    [Fact]
    public void Decrypt_WithKeyOfAnotherPair_DoesNotGiveTheOriginalText()
    {
        RsaKeyPair alice = KeyGenerator.Generate(30, new Random(4));
        RsaKeyPair bob = KeyGenerator.Generate(30, new Random(5));

        EncryptionResult encrypted = RsaCipherService.Encrypt("Meet me at noon", alice.PublicKey, 8, 5);

        // Cudzí kľúč buď dá blok mimo ASCII (výnimka), alebo iný text, nikdy pôvodný.
        try
        {
            DecryptionResult wrong = RsaCipherService.Decrypt(encrypted.CipherBlocks, bob.PrivateKey, 8);
            Assert.NotEqual("Meet me at noon", wrong.Text);
        }
        catch (ArgumentException)
        {
            // očakávaný prípad
        }
    }
}
