using System.Numerics;
using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class NumberParserTests
{
    [Theory]
    [InlineData("123", "123")]
    [InlineData(" 1 2 3 ", "123")]          // medzery a zalomenia (napríklad zo skopírovaného kľúča) sa ignorujú
    [InlineData("12\r\n34", "1234")]
    [InlineData("0", "0")]
    [InlineData("007", "7")]
    public void TryParse_AcceptsDigitsAndIgnoresWhitespace(string text, string expected)
    {
        Assert.True(NumberParser.TryParse(text, out BigInteger value));
        Assert.Equal(BigInteger.Parse(expected), value);
    }

    [Fact]
    public void TryParse_AcceptsHugeNumber()
    {
        string digits = new('7', 400);

        Assert.True(NumberParser.TryParse(digits, out BigInteger value));
        Assert.Equal(BigInteger.Parse(digits), value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12a")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("1.5")]
    [InlineData("1e5")]
    [InlineData("0x1F")]
    [InlineData("٣")]      // arabsko-indická číslica 3
    [InlineData(null)]
    public void TryParse_RejectsEverythingElse(string? text)
    {
        Assert.False(NumberParser.TryParse(text, out BigInteger value));
        Assert.Equal(BigInteger.Zero, value);
    }
}
