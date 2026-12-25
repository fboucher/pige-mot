using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

public class GeneratorOptions
{
    /// <summary>Most words tried in a day, which bounds what is spent. Zero turns the service off.</summary>
    public int DailyLimit { get; set; } = 10;

    /// <summary>No puzzle is added while the furthest player has this many left.</summary>
    public int Target { get; set; } = 100;

    public int IntervalMinutes { get; set; } = 15;

    /// <summary>Pause between two searches on Pixabay. Downloads are spaced out by a fifth of it.</summary>
    public int RequestDelaySeconds { get; set; } = 10;
}

/// <summary>Makes one puzzle without anyone's help: a word, four photos from Pixabay, and Claude's approval.</summary>
public class PuzzleGenerator(
    DataApiClient dataApi, WordIdeaService ideas, PhotoSearch photos, PuzzleReviewer reviewer,
    ImageBank bank, PuzzleAdminService admin, IOptions<GeneratorOptions> options)
{
    private const int CandidatesPerPicture = 3;
    private const int MaxFailures = 3;

    /// <summary>Tries one word and records what happened.</summary>
    public async Task<GeneratorLog> CreateOneAsync(CancellationToken stop)
    {
        var (idea, error) = await NextIdeaAsync(GivenUp(await dataApi.GetGeneratorLogAsync()));
        if (idea is null)
        {
            return await LogAsync("", GeneratorLog.Failed, error!);
        }

        var candidates = new List<List<(Photo Photo, byte[] Picture)>>();
        var taken = new HashSet<long>();
        foreach (var term in idea.Terms)
        {
            await Task.Delay(TimeSpan.FromSeconds(options.Value.RequestDelaySeconds), stop);
            var (page, searchError) = await photos.SearchAsync(term, "en");
            if (page is null)
            {
                return await LogAsync(idea.Word, GeneratorLog.Failed, searchError!);
            }
            var group = new List<(Photo, byte[])>();
            foreach (var photo in page.Photos.Where(photo => !taken.Contains(photo.Id)))
            {
                await Task.Delay(TimeSpan.FromSeconds(options.Value.RequestDelaySeconds / 5.0), stop);
                if (await photos.DownloadPreviewAsync(photo) is { } content && ImageProcessor.Process(content) is { } picture)
                {
                    taken.Add(photo.Id);
                    group.Add((photo, picture));
                }
                if (group.Count == CandidatesPerPicture)
                {
                    break;
                }
            }
            if (group.Count == 0)
            {
                return await LogAsync(idea.Word, GeneratorLog.Rejected, $"Aucune photo pour « {term} ».");
            }
            candidates.Add(group);
        }

        var review = await reviewer.ReviewAsync(idea, [.. candidates.Select(group => group.Select(c => c.Picture).ToList())]);
        if (review.Choices is null)
        {
            return await LogAsync(idea.Word, review.Failed ? GeneratorLog.Failed : GeneratorLog.Rejected, review.Reason, review);
        }

        var all = candidates.SelectMany(group => group).ToList();
        var inputs = new List<ImageInput>();
        foreach (var (choice, term) in review.Choices.Zip(idea.Terms))
        {
            var (image, imageError) = await bank.AddAsync(all[choice - 1].Photo, term);
            if (image is null)
            {
                return await LogAsync(idea.Word, GeneratorLog.Failed, imageError!, review);
            }
            inputs.Add(new(image.Id, null, image.Source, image.Author, image.LicenseNotes));
        }
        return await admin.CreateAsync(idea.Word, inputs) is { } puzzleError
            ? await LogAsync(idea.Word, GeneratorLog.Rejected, puzzleError, review)
            : await LogAsync(idea.Word, GeneratorLog.Published, review.Reason, review);
    }

    /// <summary>Words not to try again: rejected, or failed so often that they would block the others.</summary>
    public static HashSet<string> GivenUp(IEnumerable<GeneratorLog> log) =>
    [
        .. log.GroupBy(entry => entry.Word)
            .Where(word => word.Any(entry => entry.Outcome == GeneratorLog.Rejected)
                || word.Count(entry => entry.Outcome == GeneratorLog.Failed) >= MaxFailures)
            .Select(word => word.Key),
    ];

    /// <summary>A suggested word that waits, or else one of new suggestions.</summary>
    private async Task<(WordIdea? Idea, string? Error)> NextIdeaAsync(HashSet<string> rejected)
    {
        WordIdea? Waiting(WordIdeas all) => all.Suggested.FirstOrDefault(idea => !rejected.Contains(idea.Word));

        if (Waiting(await ideas.LoadAsync()) is { } known)
        {
            return (known, null);
        }
        var error = await ideas.SuggestAsync();
        return Waiting(await ideas.LoadAsync()) is { } found
            ? (found, null)
            : (null, error ?? "Aucun nouveau mot à essayer.");
    }

    private async Task<GeneratorLog> LogAsync(string word, string outcome, string detail, Review? review = null)
    {
        var entry = new GeneratorLog(
            Guid.NewGuid(), word, outcome, detail, review?.InputTokens ?? 0, review?.OutputTokens ?? 0);
        await dataApi.CreateGeneratorLogAsync(entry);
        return entry;
    }
}
