using System.Globalization;
using PigeMot.Web.Game;

namespace PigeMot.Tests;

public class GameCalendarTests
{
    [Theory]
    // Winter: midnight is 05:00 UTC.
    [InlineData("2026-12-25T04:59:59Z", "2026-12-24")]
    [InlineData("2026-12-25T05:00:00Z", "2026-12-25")]
    // Summer: midnight is 04:00 UTC.
    [InlineData("2027-07-01T03:59:59Z", "2027-06-30")]
    [InlineData("2027-07-01T04:00:00Z", "2027-07-01")]
    // Clocks go forward on 2027-03-14: that day starts in winter time and ends in summer time.
    [InlineData("2027-03-14T04:59:59Z", "2027-03-13")]
    [InlineData("2027-03-14T05:00:00Z", "2027-03-14")]
    [InlineData("2027-03-15T03:59:59Z", "2027-03-14")]
    [InlineData("2027-03-15T04:00:00Z", "2027-03-15")]
    // Clocks go back on 2027-11-07.
    [InlineData("2027-11-07T04:00:00Z", "2027-11-07")]
    [InlineData("2027-11-08T04:59:59Z", "2027-11-07")]
    [InlineData("2027-11-08T05:00:00Z", "2027-11-08")]
    public void Day_changes_at_midnight_in_Montreal(string utc, string expected)
    {
        var calendar = new GameCalendar(new FixedClock(DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture)));

        Assert.Equal(DateOnly.Parse(expected, CultureInfo.InvariantCulture), calendar.Today);
    }

    private class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
