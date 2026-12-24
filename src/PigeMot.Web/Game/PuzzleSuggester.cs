using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Anthropic.Services;
using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

public class SuggestionOptions
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "";
}

/// <summary>Asks Claude which words make good puzzles, and what to search for to illustrate them.</summary>
public class PuzzleSuggester(IOptions<SuggestionOptions> options, ILogger<PuzzleSuggester> logger)
{
    private const string Instructions = """
        You help prepare a French "4 Pics 1 Word" game. The player sees four photos and must find the one
        French word they share. The player is an adult who wants a relaxing game with everyday words.

        From the list of French nouns you are given, choose the eight best words. A good word has at least two
        clearly different everyday meanings that photos can show, like "avocat" (the fruit and the lawyer) or
        "glace" (ice, ice cream and a mirror). Never choose a vulgar, sexual, insulting, violent or sad word.
        Return fewer words when fewer are good.

        For each word, give:
        - word: the word exactly as written in the list.
        - meanings: its meanings, in French, a few words each, separated by semicolons.
        - searches: exactly four stock photo searches in English, of one to four words, one per photo. Spread them
          over the meanings. Each must find photos of an object, a place or a scene that shows the meaning without
          any text in the picture.
        """;

    public bool IsEnabled => options.Value is { ApiKey.Length: > 0, Model.Length: > 0 };

    /// <summary>
    /// Returns ideas for some of the words, or the reason why there are none. The reason is shown to the admin.
    /// </summary>
    public async Task<(List<WordIdea> Ideas, string? Error)> SuggestAsync(IReadOnlyList<string> words)
    {
        try
        {
            var client = new AnthropicClient { ApiKey = options.Value.ApiKey, Timeout = TimeSpan.FromMinutes(3) };
            var response = await client.Messages.Create<Reply>(new MessageCreateParams
            {
                Model = options.Value.Model,
                MaxTokens = 16000,
                System = Instructions,
                Messages = [new UserMessageParam { Content = string.Join('\n', words) }],
            });
            if (response.StopReason != "end_turn")
            {
                logger.LogWarning("Claude stopped without a complete answer: {StopReason}.", response.StopReason);
                return ([], "Claude n'a pas donné de réponse complète. Réessayez.");
            }
            var reply = Enumerable.Reverse(response.Content).Select(block => block.Parsed()).OfType<Reply>().FirstOrDefault();
            var ideas = Check(reply, words);
            return (ideas, ideas.Count > 0 ? null : "Claude n'a trouvé aucun bon mot cette fois. Réessayez.");
        }
        catch (Exception ex) when (ex is AnthropicException or HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogError(ex, "Claude could not suggest words.");
            return ([], ex switch
            {
                AnthropicUnauthorizedException or AnthropicForbiddenException => "Claude refuse la clé d'accès. Vérifiez ANTHROPIC_API_KEY.",
                AnthropicNotFoundException => "Ce modèle de Claude n'existe pas. Vérifiez ANTHROPIC_MODEL.",
                AnthropicRateLimitException => "Claude reçoit trop de demandes. Réessayez dans quelques minutes.",
                AnthropicBadRequestException => "Claude refuse la demande. Vérifiez ANTHROPIC_MODEL et le crédit du compte.",
                _ => "Claude ne répond pas. Réessayez dans quelques instants.",
            });
        }
    }

    /// <summary>Keeps the usable answers: words that were offered, once each, with four search terms.</summary>
    public static List<WordIdea> Check(Reply? reply, IReadOnlyList<string> words)
    {
        var offered = words.ToHashSet();
        var ideas = new List<WordIdea>();
        foreach (var suggestion in reply?.Suggestions ?? [])
        {
            var word = suggestion.Word.Trim().Normalize().ToLowerInvariant();
            var terms = suggestion.Searches.Select(term => term.Trim()).Where(term => term != "").ToList();
            if (terms.Count >= PuzzleAdminService.ImageCount && offered.Remove(word))
            {
                ideas.Add(new(Guid.NewGuid(), word, false, suggestion.Meanings.Trim(), terms[0], terms[1], terms[2], terms[3]));
            }
        }
        return ideas;
    }

    public class Reply
    {
        public List<Suggestion> Suggestions { get; set; } = [];
    }

    public class Suggestion
    {
        public string Word { get; set; } = "";
        public string Meanings { get; set; } = "";
        public List<string> Searches { get; set; } = [];
    }
}
