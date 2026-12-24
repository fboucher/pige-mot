namespace PigeMot.Web.Game;

/// <summary>Tells which day it is for the game: a new puzzle starts at midnight in Montréal.</summary>
public class GameCalendar(TimeProvider clock)
{
    private static readonly TimeZoneInfo Montreal = TimeZoneInfo.FindSystemTimeZoneById("America/Montreal");

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Montreal).DateTime);
}
