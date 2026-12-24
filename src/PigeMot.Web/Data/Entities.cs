namespace PigeMot.Web.Data;

// Rows as Data API Builder exposes them. Property names become snake_case column names.

public record User(Guid Id, string Username, string NormalizedUsername, string PasswordHash, string Role, int StartingCoins);

public record Image(Guid Id, string Source, string Author, string LicenseNotes);

public record Puzzle(
    Guid Id, DateOnly PlayDate, string Word, string Tiles,
    Guid Image1Id, Guid Image2Id, Guid Image3Id, Guid Image4Id);

public record SolvedPuzzle(Guid UserId, Guid PuzzleId, int CoinsEarned);

public record CoinBalance(Guid UserId, int Coins);
