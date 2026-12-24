using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class ScheduleTests
{
    private static readonly DateOnly Today = new(2026, 12, 24);

    private static List<Puzzle> PuzzlesIn(params int[] days) =>
        [.. days.Select(day => new Puzzle(Guid.NewGuid(), Today.AddDays(day), "Feu", "FEU", default, default, default, default))];

    private static IEnumerable<(int From, int To, bool HasPuzzle)> Rows(params int[] days) =>
        Schedule.Build(Today, PuzzlesIn(days))
            .Select(row => (row.From.DayNumber - Today.DayNumber, row.To.DayNumber - Today.DayNumber, row.Puzzle is not null));

    [Fact]
    public void Shows_two_weeks_when_nothing_is_scheduled() => Assert.Equal([(0, 13, false)], Rows());

    [Fact]
    public void Shows_the_gaps_between_puzzles() =>
        Assert.Equal([(0, 0, true), (1, 2, false), (3, 3, true), (4, 4, true), (5, 13, false)], Rows(0, 3, 4));

    [Fact]
    public void Goes_as_far_as_the_last_puzzle() =>
        Assert.Equal([(0, 19, false), (20, 20, true)], Rows(20));

    [Fact]
    public void Counts_the_days_without_a_puzzle_in_the_next_fourteen()
    {
        Assert.Empty(Schedule.MissingDays(Today, PuzzlesIn([.. Enumerable.Range(0, 14)])));
        // Fourteen puzzles, but one of the next fourteen days is empty.
        Assert.Equal([Today.AddDays(5)], Schedule.MissingDays(Today, PuzzlesIn([0, 1, 2, 3, 4, 6, 7, 8, 9, 10, 11, 12, 13, 14])));
    }
}
