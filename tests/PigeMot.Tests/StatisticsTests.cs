using PigeMot.Web.Components;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

// The numbers themselves are calculated by the database: see db/tests.
public class StatisticsTests
{
    private static WordStats Word(int number, int received, int withoutHint) =>
        new(Guid.NewGuid(), number, "chat", false, received, withoutHint, withoutHint, 0, 0, 0, null, null, 0);

    [Fact]
    public void The_hardest_words_come_first_and_those_nobody_had_come_last()
    {
        WordStats[] words = [Word(1, 0, 0), Word(2, 2, 2), Word(3, 3, 1), Word(4, 1, 0)];

        Assert.Equal([4, 3, 2, 1], StatsFormat.HardestFirst(words).Select(word => word.Number));
    }

    [Theory]
    [InlineData(false, new[] { 1, 3 })]
    [InlineData(true, new[] { 3, 1 })]
    public void Missing_values_are_sorted_last_both_ways(bool descending, int[] expected)
    {
        int?[] rows = [null, 3, 1];

        var sorted = TableSort.By(rows, row => row, descending).ToList();

        Assert.Equal(expected, sorted.Take(2).Select(row => row!.Value));
        Assert.Null(sorted[2]);
    }

    [Theory]
    [InlineData(null, "—")]
    [InlineData(45.0, "45 s")]
    [InlineData(200.0, "3 min 20")]
    [InlineData(3900.0, "1 h 05")]
    public void Durations_are_short(double? seconds, string expected) => Assert.Equal(expected, StatsFormat.Duration(seconds));

    [Fact]
    public void A_share_shows_its_counts()
    {
        Assert.Equal("2 sur 3 (67 %)", StatsFormat.Share(2, 3));
        Assert.Equal("—", StatsFormat.Share(0, 0));
    }
}
