using System.Globalization;

namespace PigeMot.Web.Game;

/// <summary>How the statistics are written. A missing value is a dash.</summary>
public static class StatsFormat
{
    public const string None = "—";

    public static string Duration(double? seconds)
    {
        if (seconds is not { } value)
        {
            return None;
        }
        var time = TimeSpan.FromSeconds(Math.Round(value));
        return time.TotalHours >= 1 ? $"{(int)time.TotalHours} h {time.Minutes:00}"
            : time.TotalMinutes >= 1 ? $"{time.Minutes} min {time.Seconds:00}"
            : $"{time.Seconds} s";
    }

    public static string Average(double? value) => value?.ToString("0.#", French.Culture) ?? None;

    /// <summary>The counts with their percentage, because there are few players.</summary>
    public static string Share(int part, int total) =>
        total == 0 ? None : string.Create(CultureInfo.InvariantCulture, $"{part} sur {total} ({Math.Round(100.0 * part / total)} %)");

    /// <summary>Where a share sorts, or null when there is nothing to take it from.</summary>
    public static double? Ratio(int part, int total) => total == 0 ? null : (double)part / total;

    /// <summary>The words whose players most often needed a hint, or did not find them, first.</summary>
    public static IEnumerable<Data.WordStats> HardestFirst(IEnumerable<Data.WordStats> words) => words
        .OrderBy(word => word.Received == 0)
        .ThenBy(word => Ratio(word.SolvedWithoutHint, word.Received))
        .ThenBy(word => word.Number);
}
