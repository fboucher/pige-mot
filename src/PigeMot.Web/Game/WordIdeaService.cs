using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>What the ideas page shows.</summary>
/// <param name="Suggested">Suggestions that wait for a decision, oldest first.</param>
/// <param name="Rejected">Rejected words, most recent first.</param>
/// <param name="Free">Words of the list that are neither used, suggested nor rejected, most frequent first.</param>
public record WordIdeas(List<WordIdea> Suggested, List<WordIdea> Rejected, List<ListedWord> Free);

/// <summary>Finds words for the next puzzles.</summary>
public class WordIdeaService(DataApiClient dataApi, PuzzleSuggester suggester)
{
    // Enough to hold a few good words, and few enough to stay cheap.
    private const int WordsPerRequest = 300;

    public async Task<WordIdeas> LoadAsync()
    {
        var puzzles = dataApi.GetPuzzlesAsync();
        var ideas = dataApi.GetWordIdeasAsync();
        return Sort(await puzzles, await ideas, WordList.All);
    }

    public static WordIdeas Sort(IEnumerable<Puzzle> puzzles, IReadOnlyList<WordIdea> ideas, IEnumerable<ListedWord> words)
    {
        // "Pêche" and "péché" have the same tiles, so using one also uses the other.
        var used = puzzles.Select(puzzle => WordLetters.Convert(puzzle.Word)).ToHashSet();
        var known = ideas.Select(idea => idea.Word).ToHashSet();
        return new(
            [.. ideas.Where(idea => !idea.Rejected && !used.Contains(WordLetters.Convert(idea.Word)))],
            [.. ideas.Where(idea => idea.Rejected).Reverse()],
            [.. words.Where(word => !used.Contains(word.Letters) && !known.Contains(word.Word))]);
    }

    /// <summary>Saves new suggestions and returns null, or returns the reason why there are none.</summary>
    public async Task<string?> SuggestAsync()
    {
        var free = (await LoadAsync()).Free;
        // A random part of the list each time, so that every word gets its chance.
        string[] words = [.. free.OrderBy(_ => Random.Shared.Next()).Take(WordsPerRequest).Select(word => word.Word)];
        if (words.Length == 0)
        {
            return "Tous les mots de la liste ont déjà servi.";
        }
        var (ideas, error) = await suggester.SuggestAsync(words);
        foreach (var idea in ideas)
        {
            await dataApi.TryCreateWordIdeaAsync(idea);
        }
        return error;
    }

    public Task RejectAsync(WordIdea idea) => dataApi.UpdateWordIdeaAsync(idea.Id, rejected: true);

    /// <summary>Rejects a word of the list. Does nothing when another page just suggested or rejected it.</summary>
    public Task RejectAsync(ListedWord word) => dataApi.TryCreateWordIdeaAsync(WordIdea.Reject(word.Word));

    /// <summary>Offers a rejected word again, as a suggestion if it was one.</summary>
    public Task RestoreAsync(WordIdea idea) =>
        idea.Meanings == "" ? dataApi.DeleteWordIdeaAsync(idea.Id) : dataApi.UpdateWordIdeaAsync(idea.Id, rejected: false);
}
