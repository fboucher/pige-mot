namespace PigeMot.Web.Game;

/// <summary>Tells which day it is for the game: days change at midnight in Montréal.</summary>
public class GameCalendar(TimeProvider clock)
{
    private static readonly TimeZoneInfo Montreal = TimeZoneInfo.FindSystemTimeZoneById("America/Montreal");

    public DateOnly Today => DayOf(clock.GetUtcNow());

    public DateOnly DayOf(DateTimeOffset moment) => DateOnly.FromDateTime(LocalTime(moment));

    /// <summary>The date and time in Montréal.</summary>
    public DateTime LocalTime(DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Montreal).DateTime;
}
