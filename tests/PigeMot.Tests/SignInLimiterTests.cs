using System.Net;
using PigeMot.Web.Accounts;

namespace PigeMot.Tests;

public class SignInLimiterTests
{
    private static readonly IPAddress Attacker = IPAddress.Parse("203.0.113.7");
    private static readonly IPAddress Player = IPAddress.Parse("198.51.100.4");

    private readonly ManualClock clock = new();
    private readonly SignInLimiter limiter;

    public SignInLimiterTests() => limiter = new(clock);

    [Fact]
    public void Refuses_after_several_wrong_passwords_then_allows_again()
    {
        Fail(Attacker, SignInLimiter.FreeAttempts);

        Assert.Equal(TimeSpan.FromMinutes(1), limiter.Begin(Attacker));
        clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Null(limiter.Begin(Attacker));
        // That one was wrong too, so the next wait is longer.
        Assert.Equal(TimeSpan.FromMinutes(2), limiter.Begin(Attacker));
    }

    [Fact]
    public void Waits_at_most_fifteen_minutes()
    {
        for (var i = 0; i < 50; i++)
        {
            limiter.Begin(Attacker);
            clock.Advance(TimeSpan.FromMinutes(15));
        }

        Assert.Null(limiter.Begin(Attacker));
        Assert.Equal(TimeSpan.FromMinutes(15), limiter.Begin(Attacker));
    }

    [Fact]
    public void Does_not_refuse_other_addresses()
    {
        Fail(Attacker, 20);

        Assert.Null(limiter.Begin(Player));
    }

    [Fact]
    public void A_right_password_starts_the_count_again()
    {
        Fail(Player, SignInLimiter.FreeAttempts - 1);
        limiter.Succeeded(Player);
        Fail(Player, SignInLimiter.FreeAttempts - 1);

        Assert.Null(limiter.Begin(Player));
    }

    [Fact]
    public void An_attempt_that_could_not_be_checked_does_not_count()
    {
        for (var i = 0; i < 20; i++)
        {
            Assert.Null(limiter.Begin(Player));
            limiter.Undo(Player);
        }
    }

    [Theory]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2:ffff::9", true)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:3::1", false)]
    [InlineData("203.0.113.7", "::ffff:203.0.113.7", true)]
    public void Counts_addresses_of_one_customer_together(string first, string second, bool together)
    {
        Fail(IPAddress.Parse(first), SignInLimiter.FreeAttempts);

        Assert.Equal(together, limiter.Begin(IPAddress.Parse(second)) is not null);
    }

    private void Fail(IPAddress address, int times)
    {
        for (var i = 0; i < times; i++)
        {
            limiter.Begin(address);
        }
    }

    private class ManualClock : TimeProvider
    {
        private DateTimeOffset now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => now;

        public void Advance(TimeSpan time) => now += time;
    }
}
