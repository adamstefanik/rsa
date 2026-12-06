using System.Globalization;
using System.Text;

namespace RsaCipher.Core.Services;

/// <summary>Pripraví text na šifrovanie: odstráni diakritiku a ponechá iba tlačiteľné znaky ASCII.</summary>
public static class TextFilter
{
    /// <summary>Prvý povolený znak: medzera (kód 32).</summary>
    public const char FirstAllowed = ' ';

    /// <summary>Posledný povolený znak: vlnovka (kód 126).</summary>
    public const char LastAllowed = '~';

    public static string RemoveDiacritics(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        // FormD rozloží znak na základné písmeno a diakritické znamienko (č -> c + ˇ).
        var result = new StringBuilder();
        foreach (char c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                result.Append(c);
            }
        }
        return result.ToString();
    }

    /// <summary>
    /// Odstráni diakritiku, tabulátor a zalomenie riadku zmení na medzeru a zahodí všetko mimo ASCII 32 až 126.
    /// Veľkosť písmen, číslice, medzery aj interpunkcia ostávajú, lebo RSA zo zadania pracuje s ASCII.
    /// </summary>
    public static string Filter(string? text)
    {
        // CRLF je jedno zalomenie riadku, preto sa najprv nahradí ako celok, inak by vznikli dve medzery.
        string normalized = RemoveDiacritics(text).Replace("\r\n", " ");

        var result = new StringBuilder();
        foreach (char c in normalized)
        {
            if (c is '\r' or '\n' or '\t')
            {
                result.Append(' ');
            }
            else if (c >= FirstAllowed && c <= LastAllowed)
            {
                result.Append(c);
            }
        }
        return result.ToString();
    }
}
