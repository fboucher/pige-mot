using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>
/// What the player may see. The word stays null until the puzzle is solved. RevealedTiles gives the
/// tile of each slot that was revealed, and RemovedTiles lists the wrong tiles once they are removed.
/// </summary>
public record PuzzleView(
    Guid Id, int Number, string Tiles, int LetterCount, IReadOnlyList<Guid> ImageIds, string? Word,
    IReadOnlyDictionary<int, int> RevealedTiles, IReadOnlySet<int> RemovedTiles);

/// <summary>
/// Each player meets the puzzles in their own random order. They move to the next one once they have
/// solved the one they are on.
/// </summary>
public class GameService(DataApiClient dataApi, IOptions<CoinOptions> coins, ILogger<GameService> logger)
{
    public int RevealLetterCost => coins.Value.RevealLetter;

    public int RemoveWrongLettersCost => coins.Value.RemoveWrongLetters;

    /// <summary>
    /// The puzzle the player has to solve, the same on all their devices, or null when they have
    /// solved them all.
    /// </summary>
    public async Task<PuzzleView?> GetCurrentAsync(Guid userId)
    {
        // A second try when another device gave the player a puzzle at the same moment.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var last = await dataApi.GetLastPlayerPuzzleAsync(userId);
            if (last is not null
                && await dataApi.GetPuzzleAsync(last.PuzzleId) is { Retired: false } current
                && !await dataApi.IsSolvedAsync(userId, current.Id))
            {
                return await OpenAsync(userId, current);
            }

            var done = (await dataApi.GetSolvedAsync(userId)).Select(s => s.PuzzleId).ToHashSet();
            // Withdrawn puzzles were given too, and can only be given once.
            done.UnionWith((await dataApi.GetPlayerPuzzlesAsync(userId)).Select(given => given.PuzzleId));
            var puzzles = await dataApi.GetPuzzlesAsync();
            if (Choose(puzzles, done, Random.Shared) is not { } next)
            {
                return null;
            }
            if (await dataApi.TryCreatePlayerPuzzleAsync(new(userId, (last?.Position ?? 0) + 1, next.Id)))
            {
                return await OpenAsync(userId, next);
            }
        }
        throw new HttpRequestException("Could not choose the next puzzle.");
    }

    /// <summary>One of the puzzles that can still be given, at random.</summary>
    public static Puzzle? Choose(IEnumerable<Puzzle> puzzles, IReadOnlySet<Guid> done, Random random)
    {
        var left = puzzles.Where(puzzle => !puzzle.Retired && !done.Contains(puzzle.Id)).ToList();
        return left.Count == 0 ? null : left[random.Next(left.Count)];
    }

    /// <summary>
    /// Checks an answer. When it is right, saves the solved puzzle with its coins and returns the
    /// puzzle with its word. Returns null when it is wrong.
    /// </summary>
    public async Task<PuzzleView?> TrySolveAsync(Guid userId, Guid puzzleId, string answer)
    {
        var puzzle = await GetPlayableAsync(userId, puzzleId);
        if (puzzle is null)
        {
            return null;
        }
        if (answer != WordLetters.Convert(puzzle.Word))
        {
            await RecordAsync(userId, puzzleId, PlayerAction.Wrong);
            return null;
        }
        // Does nothing when the puzzle is already solved, so the coins are earned once.
        await dataApi.SaveSolvedAsync(new(userId, puzzleId, coins.Value.Solve));
        await RecordAsync(userId, puzzleId, PlayerAction.Solved);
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
        var puzzle = await GetPlayableAsync(userId, puzzleId)
            ?? throw new InvalidOperationException("This puzzle cannot be played.");
        // Read again, because another device may have bought a hint or solved the puzzle since.
        var view = await ToViewAsync(userId, puzzle);
        if (view.Word is not null || choose(view) is not { } letterIndex)
        {
            return view;
        }
        if (!await dataApi.TryBuyHintAsync(new(userId, puzzleId, letterIndex, cost)))
        {
            return null;
        }
        await RecordAsync(userId, puzzleId, PlayerAction.Hint);
        return await ToViewAsync(userId, puzzle);
    }

    private async Task<PuzzleView> OpenAsync(Guid userId, Puzzle puzzle)
    {
        var view = await ToViewAsync(userId, puzzle);
        await RecordAsync(userId, puzzle.Id, PlayerAction.Opened);
        return view;
    }

    /// <summary>Records an action for the statistics. A failure is logged and does not stop the game.</summary>
    private async Task RecordAsync(Guid userId, Guid puzzleId, string kind)
    {
        try
        {
            await dataApi.CreatePlayerActionAsync(new(Guid.NewGuid(), userId, puzzleId, kind));
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogWarning(ex, "A player action ({Kind}) could not be recorded.", kind);
        }
    }

    /// <summary>A puzzle the player was given. The others stay secret until their turn.</summary>
    private async Task<Puzzle?> GetPlayableAsync(Guid userId, Guid puzzleId) =>
        await dataApi.WasGivenAsync(userId, puzzleId) ? await dataApi.GetPuzzleAsync(puzzleId) : null;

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
            puzzle.Id, puzzle.Number, puzzle.Tiles, letters.Length,
            puzzle.ImageIds,
            solved ? puzzle.Word : null,
            hints.Where(hint => hint.LetterIndex >= 0 && hint.LetterIndex < answer.Length)
                .ToDictionary(hint => hint.LetterIndex, hint => answer[hint.LetterIndex]),
            hints.Any(hint => hint.LetterIndex == Hint.WrongLetters)
                ? Enumerable.Range(0, puzzle.Tiles.Length).Except(answer).ToHashSet()
                : []);
    }
}
