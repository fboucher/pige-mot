using PigeMot.Web.Data;

namespace PigeMot.Web.Game;

/// <summary>A day with its puzzle, or a run of consecutive days without any.</summary>
public record ScheduleRow(DateOnly From, DateOnly To, Puzzle? Puzzle);

public static class Schedule
{
    /// <summary>The admin is warned when one of the next days, today included, has no puzzle.</summary>
    public const int WarningDays = 14;

    /// <summary>
    /// Every day from today to the last scheduled puzzle, and at least the days covered by the
    /// warning. The puzzles must start today at the earliest and be in date order.
    /// </summary>
    public static List<ScheduleRow> Build(DateOnly today, IEnumerable<Puzzle> puzzles)
    {
        var rows = new List<ScheduleRow>();
        var next = today;
        foreach (var puzzle in puzzles)
        {
            if (puzzle.PlayDate > next)
            {
                rows.Add(new(next, puzzle.PlayDate.AddDays(-1), null));
            }
            rows.Add(new(puzzle.PlayDate, puzzle.PlayDate, puzzle));
            next = puzzle.PlayDate.AddDays(1);
        }
        var end = today.AddDays(WarningDays - 1);
        if (next <= end)
        {
            rows.Add(new(next, end, null));
        }
        return rows;
    }

    /// <summary>The days covered by the warning that have no puzzle.</summary>
    public static List<DateOnly> MissingDays(DateOnly today, IEnumerable<Puzzle> puzzles) =>
        [.. Enumerable.Range(0, WarningDays).Select(today.AddDays).Except(puzzles.Select(puzzle => puzzle.PlayDate))];
}
