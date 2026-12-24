using System.Security.Cryptography;

namespace PigeMot.Web.Game;

public static class LetterTiles
{
    public const int Count = 12;

    // Letters repeat roughly as often as they do in French, so that wrong letters look plausible.
    private const string WrongLetters = "EEEEEEAAAAIIIISSSNNNRRRTTTOOOLLLUUUDDCCMMPPGBVHFQ";

    /// <summary>The letters of the answer and random wrong letters, shuffled.</summary>
    public static string Create(string letters)
    {
        var tiles = (letters + RandomNumberGenerator.GetString(WrongLetters, Count - letters.Length)).ToCharArray();
        RandomNumberGenerator.Shuffle<char>(tiles);
        return new string(tiles);
    }

    /// <summary>
    /// The index of the tile that belongs in each position of the answer. When a letter appears on
    /// more tiles than needed, the first ones count as right, so every hint agrees on which are wrong.
    /// </summary>
    public static int[] FindAnswer(string tiles, string letters)
    {
        var answer = new int[letters.Length];
        var remaining = tiles.ToCharArray();
        for (var i = 0; i < letters.Length; i++)
        {
            answer[i] = Array.IndexOf(remaining, letters[i]);
            remaining[answer[i]] = ' ';
        }
        return answer;
    }
}
