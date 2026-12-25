using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class GeneratorTests
{
    [Theory]
    [InlineData(false, false, 0, 0, GeneratorState.NotConfigured)]
    [InlineData(true, true, 0, 0, GeneratorState.Paused)]
    [InlineData(true, false, 10, 0, GeneratorState.DailyLimitReached)]
    [InlineData(true, false, 9, 100, GeneratorState.EnoughPuzzles)]
    [InlineData(true, false, 9, 99, GeneratorState.Active)]
    public void Works_only_when_allowed_and_needed(bool configured, bool paused, int today, int waiting, GeneratorState expected) =>
        Assert.Equal(expected, GeneratorService.Decide(configured, paused, today, new(waiting, waiting), new()));

    [Fact]
    public void Gives_up_on_a_rejected_word_or_one_that_keeps_failing()
    {
        static GeneratorLog Entry(string word, string outcome) => new(Guid.NewGuid(), word, outcome, "");

        var givenUp = PuzzleGenerator.GivenUp(
        [
            Entry("refusé", GeneratorLog.Rejected),
            Entry("cassé", GeneratorLog.Failed), Entry("cassé", GeneratorLog.Failed), Entry("cassé", GeneratorLog.Failed),
            Entry("malchance", GeneratorLog.Failed), Entry("malchance", GeneratorLog.Failed),
        ]);

        Assert.Equal(["cassé", "refusé"], givenUp.Order(StringComparer.Ordinal));
    }

    private static IReadOnlyList<int>? Check(bool approved, params int[] choices) =>
        PuzzleReviewer.Check(new() { Approved = approved, Choices = [.. choices] }, [3, 3, 1, 3]);

    [Fact]
    public void Takes_one_candidate_of_each_picture() => Assert.Equal([2, 4, 7, 10], Check(true, 2, 4, 7, 10));

    [Fact]
    public void Refuses_a_choice_that_is_not_approved_or_not_of_its_picture()
    {
        Assert.Null(Check(false, 2, 4, 7, 10));
        Assert.Null(Check(true, 2, 3, 7, 10));
        Assert.Null(Check(true, 2, 4, 7, 11));
        Assert.Null(Check(true, 2, 4, 7));
    }
}
