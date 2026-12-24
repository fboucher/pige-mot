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
}
