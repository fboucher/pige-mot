using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class WordLettersTests
{
    [Theory]
    [InlineData("glace", "GLACE")]
    [InlineData("Étoile", "ETOILE")]
    [InlineData("e\u0301toile", "ETOILE")]
    [InlineData("cœur", "COEUR")]
    [InlineData("ŒUF", "OEUF")]
    [InlineData("nævus", "NAEVUS")]
    [InlineData("façade", "FACADE")]
    [InlineData("maïs", "MAIS")]
    [InlineData(" feu ", "FEU")]
    public void Removes_accents_and_ligatures(string word, string expected)
    {
        Assert.True(WordLetters.TryConvert(word, out var letters));
        Assert.Equal(expected, letters);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("or")]
    [InlineData("chocolats")]
    [InlineData("chœurale")] // 8 characters, but 9 tiles
    [InlineData("arc en")]
    [InlineData("l'eau")]
    [InlineData("porte-clé")]
    [InlineData("mot2")]
    public void Refuses_words_that_do_not_fit(string? word) =>
        Assert.False(WordLetters.TryConvert(word, out _));
}
