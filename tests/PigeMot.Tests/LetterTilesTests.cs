using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class LetterTilesTests
{
    [Theory]
    [InlineData("FEU")]
    [InlineData("COEUR")]
    [InlineData("MONTAGNE")]
    public void Contain_the_answer_and_wrong_letters(string answer)
    {
        for (var run = 0; run < 100; run++)
        {
            var tiles = LetterTiles.Create(answer).ToList();

            Assert.Equal(LetterTiles.Count, tiles.Count);
            Assert.All(tiles, tile => Assert.InRange(tile, 'A', 'Z'));
            Assert.All(answer, letter => Assert.True(tiles.Remove(letter)));
        }
    }
}
