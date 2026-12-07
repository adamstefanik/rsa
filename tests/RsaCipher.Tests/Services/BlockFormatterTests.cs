using System.Numerics;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class BlockFormatterTests
{
    private static readonly BigInteger[] OneTwoThree = { 1, 22, 333 };

    [Fact]
    public void Format_PutsEachBlockOnItsOwnLine()
    {
        string expected = string.Join(Environment.NewLine, "1", "22", "333");

        Assert.Equal(expected, BlockFormatter.Format(OneTwoThree));
    }

    [Fact]
    public void Format_NoBlocks_GivesEmptyText()
    {
        Assert.Equal("", BlockFormatter.Format(Array.Empty<BigInteger>()));
    }

    [Theory]
    [InlineData("1 22 333")]
    [InlineData("1\n22\r\n333")]
    [InlineData("  1,22;333  ")]
    [InlineData("1\t22\n\n333\n")]
    public void Parse_AcceptsWhitespaceCommasAndSemicolons(string text)
    {
        Assert.Equal(OneTwoThree, BlockFormatter.Parse(text).ToArray());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Parse_NothingToRead_GivesNoBlocks(string? text)
    {
        Assert.Empty(BlockFormatter.Parse(text));
    }

    [Theory]
    [InlineData("12a")]
    [InlineData("-5")]
    [InlineData("1.5")]
    [InlineData("+3")]
    [InlineData("0x1F")]
    public void Parse_BadToken_ThrowsAndNamesIt(string token)
    {
        var exception = Assert.Throws<FormatException>(() => BlockFormatter.Parse("1 " + token + " 3"));

        Assert.Contains(token, exception.Message);
    }

    [Fact]
    public void Format_ThenParse_RestoresHugeBlocks()
    {
        BigInteger[] blocks = { BigInteger.Pow(10, 300) + 7, BigInteger.Pow(3, 500), 0 };

        Assert.Equal(blocks, BlockFormatter.Parse(BlockFormatter.Format(blocks)).ToArray());
    }
}
