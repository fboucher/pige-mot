using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class NextPuzzleTests
{
    private static Puzzle Puzzle(int number, bool retired = false) => new(
        Guid.NewGuid(), "chat", "CHATXXXXXXXX",
        Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), number, retired);

    [Fact]
    public void Never_gives_a_withdrawn_puzzle_or_one_the_player_had()
    {
        Puzzle[] puzzles = [Puzzle(1), Puzzle(2, retired: true), Puzzle(3)];
        var done = new HashSet<Guid> { puzzles[0].Id };

        for (var seed = 0; seed < 20; seed++)
        {
            Assert.Equal(3, GameService.Choose(puzzles, done, new Random(seed))?.Number);
        }
    }

    [Fact]
    public void The_order_is_random()
    {
        Puzzle[] puzzles = [Puzzle(1), Puzzle(2), Puzzle(3), Puzzle(4)];

        var first = Enumerable.Range(0, 100)
            .Select(seed => GameService.Choose(puzzles, new HashSet<Guid>(), new Random(seed))!.Number)
            .Distinct()
            .Order();

        Assert.Equal([1, 2, 3, 4], first);
    }

    [Fact]
    public void Nothing_is_left_once_every_puzzle_was_given()
    {
        var puzzle = Puzzle(1);

        Assert.Null(GameService.Choose([puzzle], new HashSet<Guid> { puzzle.Id }, new Random(1)));
        Assert.Null(GameService.Choose([], new HashSet<Guid>(), new Random(1)));
    }
}
