using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;

namespace PigeMot.Web.Game;

/// <summary>Converts a French word to the plain letters used on the tiles.</summary>
public static class WordLetters
{
    public const int MinLength = 3;
    public const int MaxLength = 8;

    /// <summary>
    /// Returns A to Z letters only: "Cœur" gives "COEUR". Fails when the word has any other
    /// character, or when the result is not 3 to 8 letters long.
    /// </summary>
    public static bool TryConvert(string? word, [NotNullWhen(true)] out string? letters)
    {
        letters = Fold(word);
        if (letters?.Length is >= MinLength and <= MaxLength)
        {
            return true;
        }
        letters = null;
        return false;
    }

    /// <summary>The A to Z letters of a text of any length, or null when it has any other character.</summary>
    public static string? Fold(string? text)
    {
        var expanded = (text ?? "").Trim().ToUpperInvariant()
            .Replace("Œ", "OE")
            .Replace("Æ", "AE")
            .Normalize(NormalizationForm.FormD);

        var result = new StringBuilder();
        foreach (var c in expanded)
        {
            if (char.IsAsciiLetterUpper(c))
            {
                result.Append(c);
            }
            else if (char.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                return null;
            }
        }
        return result.ToString();
    }

    public static string Convert(string word) =>
        TryConvert(word, out var letters)
            ? letters
            : throw new ArgumentException("The word cannot be written with letter tiles.", nameof(word));
}
