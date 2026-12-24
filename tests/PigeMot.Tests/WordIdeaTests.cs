using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class WordIdeaTests
{
    private static Puzzle Puzzle(string word) =>
        new(Guid.NewGuid(), new(2026, 12, 24), word, "", default, default, default, default);

    private static WordIdea Idea(string word) => new(Guid.NewGuid(), word, false, "sens", "a", "b", "c", "d");

    private static PuzzleSuggester.Reply Reply(string word, params string[] searches) =>
        new() { Suggestions = [new() { Word = word, Meanings = "sens", Searches = [.. searches] }] };

    [Fact]
    public void Every_listed_word_fits_the_tiles()
    {
        Assert.NotEmpty(WordList.All);
        Assert.All(WordList.All, word => Assert.Equal(WordLetters.Convert(word.Word), word.Letters));
    }

    [Fact]
    public void Used_suggested_and_rejected_words_are_not_offered_again()
    {
        List<ListedWord> words = [new("pêche", "PECHE"), new("péché", "PECHE"), new("glace", "GLACE"), new("temps", "TEMPS"), new("souris", "SOURIS")];

        var ideas = WordIdeaService.Sort([Puzzle("Pêche")], [Idea("glace"), WordIdea.Reject("temps")], words);

        Assert.Equal(["glace"], ideas.Suggested.Select(idea => idea.Word));
        Assert.Equal(["temps"], ideas.Rejected.Select(idea => idea.Word));
        Assert.Equal(["souris"], ideas.Free.Select(word => word.Word));
    }

    [Fact]
    public void A_suggestion_disappears_once_it_is_a_puzzle() =>
        Assert.Empty(WordIdeaService.Sort([Puzzle("Glace")], [Idea("glace")], []).Suggested);

    [Fact]
    public void Keeps_a_suggestion_with_its_search_terms()
    {
        var idea = Assert.Single(PuzzleSuggester.Check(Reply(" Glace ", "ice", "ice cream", "mirror", "frozen lake"), ["glace"]));
        Assert.Equal("glace", idea.Word);
        Assert.Equal(["ice", "ice cream", "mirror", "frozen lake"], idea.Terms);
    }

    [Fact]
    public void Drops_words_that_were_not_offered_or_lack_search_terms()
    {
        Assert.Empty(PuzzleSuggester.Check(Reply("avocat", "a", "b", "c", "d"), ["glace"]));
        Assert.Empty(PuzzleSuggester.Check(Reply("glace", "a", "b", " "), ["glace"]));
        Assert.Empty(PuzzleSuggester.Check(null, ["glace"]));
    }

    [Theory]
    [InlineData("é", "E")]
    [InlineData("cœ", "COE")]
    [InlineData("a b", null)]
    public void Search_text_can_have_any_length(string text, string? letters) => Assert.Equal(letters, WordLetters.Fold(text));
}
