using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>
/// What the player may see. The word stays null until the puzzle is solved. RevealedTiles gives the
/// tile of each slot that was revealed, and RemovedTiles lists the wrong tiles once they are removed.
/// </summary>
public record PuzzleView(
    Guid Id, DateOnly Date, string Tiles, int LetterCount, IReadOnlyList<Guid> ImageIds, string? Word,
    IReadOnlyDictionary<int, int> RevealedTiles, IReadOnlySet<int> RemovedTiles);

/// <summary>A past day of the archive. The word is null until the player has found it.</summary>
public record ArchiveDay(DateOnly Date, string? Word);

public class GameService(DataApiClient dataApi, GameCalendar calendar, IOptions<CoinOptions> coins)
{
    public int RevealLetterCost => coins.Value.RevealLetter;

    public int RemoveWrongLettersCost => coins.Value.RemoveWrongLetters;

    /// <summary>The puzzle of a day, or null when there is none or when the day has not come yet.</summary>
    public async Task<PuzzleView?> GetAsync(Guid userId, DateOnly date) =>
        date <= calendar.Today && await dataApi.GetPuzzleByDateAsync(date) is { } puzzle
            ? await ToViewAsync(userId, puzzle)
            : null;

    /// <summary>The days before today that have a puzzle, most recent first.</summary>
    public async Task<List<ArchiveDay>> GetArchiveAsync(Guid userId)
    {
        var solved = (await dataApi.GetSolvedAsync(userId)).Select(s => s.PuzzleId).ToHashSet();
        return
        [
            .. (await dataApi.GetPuzzlesBeforeAsync(calendar.Today))
                .Select(puzzle => new ArchiveDay(puzzle.PlayDate, solved.Contains(puzzle.Id) ? puzzle.Word : null)),
        ];
    }

    /// <summary>
    /// Checks an answer. When it is right, saves the solved puzzle with its coins and returns the
    /// puzzle with its word. Returns null when it is wrong.
    /// </summary>
    public async Task<PuzzleView?> TrySolveAsync(Guid userId, Guid puzzleId, string answer)
    {
        var puzzle = await GetPlayableAsync(puzzleId);
        if (puzzle is null || answer != WordLetters.Convert(puzzle.Word))
        {
            return null;
        }
        // Does nothing when the puzzle is already solved, so the coins are earned once.
        await dataApi.SaveSolvedAsync(new(userId, puzzleId, coins.Value.Solve));
        return ToView(puzzle, solved: true, []);
    }

    /// <summary>
    /// Sells one letter: the first of the player's empty slots, or else the first letter that is not
    /// revealed yet. It never depends on whether the placed letters are right, because that would
    /// tell the player more than what they paid for. Returns null when they do not have enough coins.
    /// </summary>
    public Task<PuzzleView?> RevealLetterAsync(Guid userId, Guid puzzleId, IEnumerable<int> emptySlots) =>
        BuyAsync(userId, puzzleId, RevealLetterCost, view =>
        {
            var hidden = Enumerable.Range(0, view.LetterCount).Where(slot => !view.RevealedTiles.ContainsKey(slot)).ToList();
            return hidden.Intersect(emptySlots).Concat(hidden).Select(slot => (int?)slot).FirstOrDefault();
        });

    /// <summary>Removes every letter that is not in the word. Returns null when the player does not have enough coins.</summary>
    public Task<PuzzleView?> RemoveWrongLettersAsync(Guid userId, Guid puzzleId) =>
        BuyAsync(userId, puzzleId, RemoveWrongLettersCost, view => view.RemovedTiles.Count > 0 ? null : Hint.WrongLetters);

    public Task<int> GetCoinsAsync(Guid userId) => dataApi.GetCoinsAsync(userId);

    /// <summary>Buys the hint that <paramref name="choose"/> picks. Nothing is charged when it picks none.</summary>
    private async Task<PuzzleView?> BuyAsync(Guid userId, Guid puzzleId, int cost, Func<PuzzleView, int?> choose)
    {
        var puzzle = await GetPlayableAsync(puzzleId)
            ?? throw new InvalidOperationException("This puzzle cannot be played.");
        // Read again, because another device may have bought a hint or solved the puzzle since.
        var view = await ToViewAsync(userId, puzzle);
        if (view.Word is not null || choose(view) is not { } letterIndex)
        {
            return view;
        }
        return await dataApi.TryBuyHintAsync(new(userId, puzzleId, letterIndex, cost))
            ? await ToViewAsync(userId, puzzle)
            : null;
    }

    private async Task<Puzzle?> GetPlayableAsync(Guid puzzleId) =>
        await dataApi.GetPuzzleAsync(puzzleId) is { } puzzle && puzzle.PlayDate <= calendar.Today ? puzzle : null;

    private async Task<PuzzleView> ToViewAsync(Guid userId, Puzzle puzzle)
    {
        var solved = await dataApi.IsSolvedAsync(userId, puzzle.Id);
        return ToView(puzzle, solved, solved ? [] : await dataApi.GetHintsAsync(userId, puzzle.Id));
    }

    public static PuzzleView ToView(Puzzle puzzle, bool solved, IReadOnlyCollection<Hint> hints)
    {
        var letters = WordLetters.Convert(puzzle.Word);
        var answer = LetterTiles.FindAnswer(puzzle.Tiles, letters);
        return new(
            puzzle.Id, puzzle.PlayDate, puzzle.Tiles, letters.Length,
            puzzle.ImageIds,
            solved ? puzzle.Word : null,
            hints.Where(hint => hint.LetterIndex >= 0 && hint.LetterIndex < answer.Length)
                .ToDictionary(hint => hint.LetterIndex, hint => answer[hint.LetterIndex]),
            hints.Any(hint => hint.LetterIndex == Hint.WrongLetters)
                ? Enumerable.Range(0, puzzle.Tiles.Length).Except(answer).ToHashSet()
                : []);
    }
}
