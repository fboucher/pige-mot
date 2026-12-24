using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>What the player may see. The word stays null until the puzzle is solved.</summary>
public record PuzzleView(
    Guid Id, DateOnly Date, string Tiles, int LetterCount, IReadOnlyList<Guid> ImageIds, string? Word);

public class GameService(DataApiClient dataApi, GameCalendar calendar, IOptions<CoinOptions> coins)
{
    public async Task<PuzzleView?> GetTodayAsync(Guid userId)
    {
        var puzzle = await dataApi.GetPuzzleByDateAsync(calendar.Today);
        if (puzzle is null)
        {
            return null;
        }
        var solved = await dataApi.IsSolvedAsync(userId, puzzle.Id);
        return ToView(puzzle, solved);
    }

    /// <summary>
    /// Checks an answer. When it is right, saves the solved puzzle with its coins and returns the
    /// puzzle with its word. Returns null when it is wrong.
    /// </summary>
    public async Task<PuzzleView?> TrySolveAsync(Guid userId, Guid puzzleId, string answer)
    {
        var puzzle = await dataApi.GetPuzzleAsync(puzzleId);
        if (puzzle is null || puzzle.PlayDate > calendar.Today || answer != WordLetters.Convert(puzzle.Word))
        {
            return null;
        }
        // Does nothing when the puzzle is already solved, so the coins are earned once.
        await dataApi.SaveSolvedAsync(new(userId, puzzleId, coins.Value.Solve));
        return ToView(puzzle, solved: true);
    }

    public Task<int> GetCoinsAsync(Guid userId) => dataApi.GetCoinsAsync(userId);

    private static PuzzleView ToView(Puzzle puzzle, bool solved) => new(
        puzzle.Id, puzzle.PlayDate, puzzle.Tiles, WordLetters.Convert(puzzle.Word).Length,
        [puzzle.Image1Id, puzzle.Image2Id, puzzle.Image3Id, puzzle.Image4Id],
        solved ? puzzle.Word : null);
}
