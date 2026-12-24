namespace PigeMot.Web.Data;

// Rows as Data API Builder exposes them. Property names become snake_case column names.

public record User(Guid Id, string Username, string NormalizedUsername, string PasswordHash, string Role, int StartingCoins);

public record Image(Guid Id, string Source, string Author, string LicenseNotes);

public record Puzzle(
    Guid Id, DateOnly PlayDate, string Word, string Tiles,
    Guid Image1Id, Guid Image2Id, Guid Image3Id, Guid Image4Id);

public record SolvedPuzzle(Guid UserId, Guid PuzzleId, int CoinsEarned);

/// <summary>A hint that was bought: the position of a revealed letter, or <see cref="WrongLetters"/>.</summary>
public record Hint(Guid UserId, Guid PuzzleId, int LetterIndex, int Cost)
{
    public const int WrongLetters = -1;
}

public record CoinBalance(Guid UserId, int Coins);
