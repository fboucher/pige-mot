using System.Text.Json.Serialization;

namespace PigeMot.Web.Data;

// Rows as Data API Builder exposes them. Property names become snake_case column names.

public record User(Guid Id, string Username, string NormalizedUsername, string PasswordHash, string Role, int StartingCoins,
    int SessionVersion = 0, bool Blocked = false);

/// <summary>A Google account that may sign in as a user. The email is in lower case.</summary>
public record AllowedEmail(string Email, Guid UserId);

/// <param name="Tags">Words that help the admin find the image again. Never shown to players.</param>
public record Image(Guid Id, string Source, string Author, string LicenseNotes, string Tags = "");

/// <param name="Number">Given by the database: leave it at zero for a new puzzle.</param>
/// <param name="Retired">Withdrawn: no player is given it any more.</param>
public record Puzzle(
    Guid Id, string Word, string Tiles,
    Guid Image1Id, Guid Image2Id, Guid Image3Id, Guid Image4Id,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Number = 0,
    bool Retired = false)
{
    [JsonIgnore]
    public IReadOnlyList<Guid> ImageIds => [Image1Id, Image2Id, Image3Id, Image4Id];
}

/// <summary>
/// A word to turn into a puzzle, with a search term for each picture, or a rejected word.
/// The word is in lower case, with its accents.
/// </summary>
public record WordIdea(Guid Id, string Word, bool Rejected, string Meanings, string Term1, string Term2, string Term3, string Term4)
{
    [JsonIgnore]
    public IReadOnlyList<string> Terms => [Term1, Term2, Term3, Term4];

    public static WordIdea Reject(string word) => new(Guid.NewGuid(), word, true, "", "", "", "", "");
}

/// <summary>A puzzle given to a player. The one with the highest position is the one they are on.</summary>
public record PlayerPuzzle(Guid UserId, int Position, Guid PuzzleId);

/// <summary>The puzzles that are not withdrawn, and how many the furthest player has left.</summary>
public record PuzzleStock(int Total, int Waiting);

/// <summary>What the background service did with a word. The detail is shown to the admin.</summary>
public record GeneratorLog(
    Guid Id, string Word, string Outcome, string Detail, int InputTokens = 0, int OutputTokens = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] DateTimeOffset CreatedAt = default)
{
    public const string Published = "published";
    public const string Rejected = "rejected";
    public const string Failed = "failed";
}

public record GeneratorSetting(int Id, bool Paused);

public record SolvedPuzzle(Guid UserId, Guid PuzzleId, int CoinsEarned);

/// <summary>The statistics of a player who is not an admin. Visit values are null before their first recorded visit.</summary>
public record PlayerStats(
    Guid UserId, string Username, DateTimeOffset? LastVisitAt, double? LastVisitSeconds, int? LastVisitSolved,
    double? SolvedPerVisit, double? VisitSeconds, int Coins, int Solved, int Hints, int Wrong,
    int Days7, int Days30, int WordsLeft, double? HintsPerSolved);

/// <param name="FirstTry">Solved without a wrong answer, out of <paramref name="TrackedSolves"/>.</param>
/// <param name="Stopped">Players still on this word who have not played for 7 days.</param>
public record WordStats(
    Guid PuzzleId, int Number, string Word, bool Retired, int Received, int Solved, int SolvedWithoutHint,
    int FirstTry, int TrackedSolves, int Hints, double? WrongPerPlayer, double? TypicalSeconds, int Stopped);

public record GlobalStats(
    int Coins, int Solved, int Hints, int Wrong, double? SolvedPerVisit, double? VisitSeconds, int Active7, int Active30);

/// <param name="Day">As yyyy-MM-dd.</param>
public record DailySolved(string Day, int Solved);

/// <param name="Week">The Monday, as yyyy-MM-dd.</param>
public record WeeklyNewPlayers(string Week, int Players);

/// <summary>A hint that was bought: the position of a revealed letter, or <see cref="WrongLetters"/>.</summary>
public record Hint(Guid UserId, Guid PuzzleId, int LetterIndex, int Cost)
{
    public const int WrongLetters = -1;
}

public record CoinBalance(Guid UserId, int Coins);

/// <summary>Something a player did on a puzzle. The database gives it its time.</summary>
public record PlayerAction(Guid Id, Guid UserId, Guid PuzzleId, string Kind)
{
    public const string Opened = "opened";
    public const string Wrong = "wrong";
    public const string Hint = "hint";
    public const string Solved = "solved";
}
