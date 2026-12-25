using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;
using Anthropic.Services;
using Microsoft.Extensions.Options;
using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>
/// The choice for a puzzle: the number of one candidate per picture, or none when no good puzzle can be
/// made of them. The reason is in French. <paramref name="Failed"/> tells that there is no judgement.
/// </summary>
public record Review(IReadOnlyList<int>? Choices, string Reason, int InputTokens = 0, int OutputTokens = 0, bool Failed = false);

/// <summary>Asks Claude to look at the candidate photos of a word, since no one else will before the players.</summary>
public class PuzzleReviewer(IOptions<SuggestionOptions> options, ILogger<PuzzleReviewer> logger)
{
    private const string Instructions = """
        You check puzzles for a French "4 Pics 1 Word" game. The player sees four photos and must find the one
        French word they share. The players are adults who want a relaxing game, and they cannot skip a puzzle,
        so a puzzle that is too hard or wrong blocks them.

        You get the word, its meanings, and for each of the four pictures a search and its numbered candidate
        photos. Choose one candidate for each picture. A good photo shows one meaning of the word clearly, as its
        main subject. Never choose a photo with text or a logo that can be read, or one that is sexual, violent,
        frightening or unkind to the people in it. The four chosen photos must be different from each other.

        Approve only when a French-speaking adult would probably find the word from your four photos together.
        When you approve, choices holds the four numbers, in the order of the pictures. Give the reason in one
        short French sentence.
        """;

    public async Task<Review> ReviewAsync(WordIdea idea, IReadOnlyList<IReadOnlyList<byte[]>> candidates)
    {
        var content = new List<ContentBlockParam>
        {
            new TextBlockParam { Text = $"Word: {idea.Word}\nMeanings: {idea.Meanings}" },
        };
        var number = 0;
        for (var picture = 0; picture < candidates.Count; picture++)
        {
            content.Add(new TextBlockParam { Text = $"Picture {picture + 1}, searched as \"{idea.Terms[picture]}\":" });
            foreach (var webp in candidates[picture])
            {
                content.Add(new TextBlockParam { Text = $"Candidate {++number}" });
                content.Add(new ImageBlockParam
                {
                    Source = new Base64ImageSource { Data = Convert.ToBase64String(webp), MediaType = MediaType.ImageWebP },
                });
            }
        }

        try
        {
            var client = new AnthropicClient { ApiKey = options.Value.ApiKey, Timeout = TimeSpan.FromMinutes(3) };
            var response = await client.Messages.Create<Reply>(new MessageCreateParams
            {
                Model = options.Value.Model,
                MaxTokens = 16000,
                System = Instructions,
                Messages = [new UserMessageParam { Content = content }],
            });
            var input = (int)response.Usage.InputTokens;
            var output = (int)response.Usage.OutputTokens;
            if (response.StopReason != "end_turn"
                || Enumerable.Reverse(response.Content).Select(block => block.Parsed()).OfType<Reply>().FirstOrDefault() is not { } reply)
            {
                logger.LogWarning("Claude stopped without a judgement: {StopReason}.", response.StopReason);
                return new(null, "Claude n'a pas donné de réponse complète.", input, output, Failed: true);
            }
            return new(Check(reply, [.. candidates.Select(group => group.Count)]), reply.Reason.Trim(), input, output);
        }
        catch (Exception ex) when (ex is AnthropicException or HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            logger.LogError(ex, "Claude could not check the pictures.");
            return new(null, "Claude ne répond pas ou refuse la demande (clé, modèle ou crédit).", Failed: true);
        }
    }

    /// <summary>The choices, or null unless approved with one candidate of each picture's own.</summary>
    public static IReadOnlyList<int>? Check(Reply reply, IReadOnlyList<int> counts)
    {
        if (!reply.Approved || reply.Choices.Count != counts.Count)
        {
            return null;
        }
        var first = 1;
        for (var picture = 0; picture < counts.Count; picture++)
        {
            if (reply.Choices[picture] < first || reply.Choices[picture] >= first + counts[picture])
            {
                return null;
            }
            first += counts[picture];
        }
        return reply.Choices;
    }

    public class Reply
    {
        public bool Approved { get; set; }
        public List<int> Choices { get; set; } = [];
        public string Reason { get; set; } = "";
    }
}
