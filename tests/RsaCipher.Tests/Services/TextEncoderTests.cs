using System.Numerics;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class TextEncoderTests
{
    [Theory]
    [InlineData("A", 8, 1, new long[] { 65 })]
    [InlineData("Ab", 8, 2, new long[] { 16738 })]                 // 01000001 01100010
    [InlineData("Ab", 7, 2, new long[] { 8418 })]                  // 1000001 1100010
    [InlineData("ABC", 8, 2, new long[] { 16706, 67 })]            // posledný blok je kratší
    [InlineData(" ", 7, 5, new long[] { 32 })]
    [InlineData(" Ab", 8, 3, new long[] { 2113890 })]              // prvý znak má úvodné nuly: 00100000
    [InlineData("Hello", 8, 5, new long[] { 310939249775 })]       // 0x48656C6C6F
    [InlineData("Hello", 8, 2, new long[] { 18533, 27756, 111 })]
    [InlineData("", 8, 4, new long[0])]
    public void TextToBlocks_JoinsCharacterBitsIntoBlocks(string text, int bitsPerChar, int charsPerBlock, long[] expected)
    {
        BigInteger[] blocks = TextEncoder.TextToBlocks(text, bitsPerChar, charsPerBlock).ToArray();

        Assert.Equal(expected.Select(value => new BigInteger(value)).ToArray(), blocks);
    }

    [Theory]
    [InlineData("é")]
    [InlineData("a\nb")]
    [InlineData("\u0000")]
    [InlineData("\u007F")]
    [InlineData("€")]
    public void TextToBlocks_CharacterOutsidePrintableAscii_Throws(string text)
    {
        Assert.Throws<ArgumentException>(() => TextEncoder.TextToBlocks(text, 8, 4));
    }

    [Theory]
    [InlineData(6)]
    [InlineData(0)]
    [InlineData(-8)]
    public void TextToBlocks_TooFewBitsPerChar_Throws(int bitsPerChar)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextEncoder.TextToBlocks("A", bitsPerChar, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TextToBlocks_NoCharactersPerBlock_Throws(int charsPerBlock)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextEncoder.TextToBlocks("A", 8, charsPerBlock));
    }

    [Theory]
    [InlineData(new long[] { 65 }, 8, "A")]
    [InlineData(new long[] { 16738 }, 8, "Ab")]
    [InlineData(new long[] { 8418 }, 7, "Ab")]
    [InlineData(new long[] { 16706, 67 }, 8, "ABC")]
    [InlineData(new long[] { 32 }, 7, " ")]
    [InlineData(new long[] { 2113890 }, 8, " Ab")]                  // chýbajúce úvodné nuly sa doplnia na násobok X
    [InlineData(new long[] { 310939249775 }, 8, "Hello")]
    [InlineData(new long[] { 18533, 27756, 111 }, 8, "Hello")]
    [InlineData(new long[0], 8, "")]
    public void BlocksToText_SplitsBitsBackIntoCharacters(long[] blocks, int bitsPerChar, string expected)
    {
        var numbers = blocks.Select(value => new BigInteger(value)).ToArray();

        Assert.Equal(expected, TextEncoder.BlocksToText(numbers, bitsPerChar));
    }

    [Theory]
    [InlineData(200)]       // mimo ASCII
    [InlineData(10)]        // riadiaci znak
    [InlineData(0)]         // NUL (úvodné nuly by sa nedali doplniť)
    [InlineData(127)]       // DEL
    [InlineData(-1)]        // záporný blok
    public void BlocksToText_InvalidCharacterCode_Throws(long block)
    {
        Assert.Throws<ArgumentException>(() => TextEncoder.BlocksToText(new[] { new BigInteger(block) }, 8));
    }

    [Fact]
    public void BlocksToText_ErrorNamesTheBadBlock()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            TextEncoder.BlocksToText(new BigInteger[] { 65, 200 }, 8));

        Assert.Contains("Block 2", exception.Message);
    }

    [Fact]
    public void BlocksToText_TooFewBitsPerChar_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TextEncoder.BlocksToText(new BigInteger[] { 65 }, 6));
    }

    [Fact]
    public void TextToBlocks_ThenBlocksToText_RestoresTheText()
    {
        string allPrintable = string.Concat(Enumerable.Range(32, 95).Select(code => (char)code));
        string[] texts =
        {
            "Ahoj Pepo, sejdeme se v 5 u mostu.",
            allPrintable,
            " leading space",
            "~~~",
            "A",
            "Zz09"
        };

        foreach (string text in texts)
        {
            foreach (int bitsPerChar in new[] { 7, 8, 9, 12, 16, 32 })
            {
                foreach (int charsPerBlock in new[] { 1, 2, 3, 5, 10, 40 })
                {
                    var blocks = TextEncoder.TextToBlocks(text, bitsPerChar, charsPerBlock);

                    Assert.Equal(text, TextEncoder.BlocksToText(blocks, bitsPerChar));
                }
            }
        }
    }

    [Fact]
    public void TextToBlocks_BlockCountIsTextLengthDividedByBlockSizeRoundedUp()
    {
        Assert.Equal(4, TextEncoder.TextToBlocks("abcdefghij", 8, 3).Count);
        Assert.Equal(2, TextEncoder.TextToBlocks("abcdef", 8, 3).Count);
    }

    [Theory]
    [InlineData(329, 8, 41)]        // n = 2^329 má 330 bitov, blok smie mať najviac 329 bitov
    [InlineData(80, 8, 10)]         // n = 2^80 má 81 bitov
    [InlineData(79, 8, 9)]          // n = 2^79 má 80 bitov, desať znakov (80 bitov) by sa nezmestilo
    public void MaxCharsPerBlock_PowerOfTwoModulus(int exponent, int bitsPerChar, int expected)
    {
        BigInteger modulus = BigInteger.One << exponent;

        Assert.Equal(expected, TextEncoder.MaxCharsPerBlock(modulus, bitsPerChar));
    }

    [Theory]
    [InlineData(3233, 7, 1)]            // 12 bitov
    [InlineData(100, 7, 0)]             // 7 bitov, ani jeden znak sa nezmestí
    [InlineData(1, 8, 0)]
    public void MaxCharsPerBlock_SmallModulus(int modulus, int bitsPerChar, int expected)
    {
        Assert.Equal(expected, TextEncoder.MaxCharsPerBlock(modulus, bitsPerChar));
    }

    [Theory]
    [InlineData(13, 8)]
    [InlineData(65, 8)]
    [InlineData(100, 8)]
    [InlineData(333, 7)]
    public void MaxCharsPerBlock_LongestTextAlwaysStaysBelowModulus(int modulusBits, int bitsPerChar)
    {
        // Najmenší modulus s danou bitovou dĺžkou je 2^(bitov - 1), ak sa zmestí on, zmestí sa každý.
        BigInteger modulus = BigInteger.One << (modulusBits - 1);
        int maxChars = TextEncoder.MaxCharsPerBlock(modulus, bitsPerChar);
        Assert.True(maxChars > 0);

        BigInteger biggestBlock = TextEncoder.TextToBlocks(new string('~', maxChars), bitsPerChar, maxChars)[0];

        Assert.True(biggestBlock < modulus);
    }
}
