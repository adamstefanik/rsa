using RsaCipher.Core.Services;

namespace RsaCipher.Tests.Services;

public class TextFilterTests
{
    [Theory]
    [InlineData("Příliš žluťoučký kůň úpěl ďábelské ódy", "Prilis zlutoucky kun upel dabelske ody")]
    [InlineData("Ľúbozvučná slovenčina: áäčďéíĺľňóôŕšťúýž", "Lubozvucna slovencina: aacdeillnoorstuyz")]
    [InlineData("naïve café", "naive cafe")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void RemoveDiacritics_StripsAccents(string? text, string expected)
    {
        Assert.Equal(expected, TextFilter.RemoveDiacritics(text));
    }

    [Theory]
    [InlineData("Ahoj Pepo, sejdeme se v 5 u mostu.", "Ahoj Pepo, sejdeme se v 5 u mostu.")]   // veľkosť písmen, číslice aj interpunkcia ostávajú
    [InlineData("Hello, World! (Test-123)...", "Hello, World! (Test-123)...")]
    [InlineData("Žluťoučký kůň", "Zlutoucky kun")]
    [InlineData("a€b", "ab")]               // € nemá rozklad na ASCII, zahodí sa
    [InlineData("a–b", "ab")]               // pomlčka
    [InlineData("a\u0000b\u007Fc", "abc")]       // riadiaci znak a DEL
    [InlineData("a\tb", "a b")]
    [InlineData("a\nb", "a b")]
    [InlineData("a\r\nb", "a b")]                // CRLF je jeden zalomený riadok, teda jedna medzera
    [InlineData("a\rb", "a b")]
    [InlineData(" ~ ", " ~ ")]                   // hranice povoleného rozsahu 32 a 126
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Filter_KeepsPrintableAscii(string? text, string expected)
    {
        Assert.Equal(expected, TextFilter.Filter(text));
    }

    [Fact]
    public void Filter_KeepsEveryPrintableAsciiCharacter()
    {
        string allPrintable = string.Concat(Enumerable.Range(32, 95).Select(code => (char)code));

        Assert.Equal(allPrintable, TextFilter.Filter(allPrintable));
    }
}
