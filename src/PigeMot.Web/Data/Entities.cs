using System.Text.Json.Serialization;

namespace PigeMot.Web.Data;

// Rows as Data API Builder exposes them. Property names become snake_case column names.

public record User(Guid Id, string Username, string NormalizedUsername, string PasswordHash, string Role, int StartingCoins,
    int SessionVersion = 0);

/// <summary>A Google account that may sign in as a user. The email is in lower case.</summary>
public record AllowedEmail(string Email, Guid UserId);

public record Image(Guid Id, string Source, string Author, string LicenseNotes);

public record Puzzle(
    Guid Id, DateOnly PlayDate, string Word, string Tiles,
    Guid Image1Id, Guid Image2Id, Guid Image3Id, Guid Image4Id)
{
    [JsonIgnore]
    public IReadOnlyList<Guid> ImageIds => [Image1Id, Image2Id, Image3Id, Image4Id];
}

public record SolvedPuzzle(Guid UserId, Guid PuzzleId, int CoinsEarned);

/// <summary>A hint that was bought: the position of a revealed letter, or <see cref="WrongLetters"/>.</summary>
public record Hint(Guid UserId, Guid PuzzleId, int LetterIndex, int Cost)
{
    public const int WrongLetters = -1;
}

public record CoinBalance(Guid UserId, int Coins);
