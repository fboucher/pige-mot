using PigeMot.Web.Accounts;

namespace PigeMot.Tests;

public class GoogleRegistrationTests
{
    [Fact]
    public void An_address_always_gives_the_same_account()
    {
        Assert.Equal(AccountService.GoogleUserId("marie@example.com"), AccountService.GoogleUserId(" Marie@Example.com "));
        Assert.NotEqual(AccountService.GoogleUserId("marie@example.com"), AccountService.GoogleUserId("paul@example.com"));
    }

    [Theory]
    [InlineData("Marie Tremblay", "Marie Tremblay")]
    [InlineData("", "marie")]
    [InlineData(null, "marie")]
    public void The_account_is_named_after_the_person(string? name, string expected) =>
        Assert.Equal(expected, AccountService.UsernameChoices("marie@example.com", name).First());

    [Fact]
    public void Every_name_to_try_fits_and_long_ones_are_cut()
    {
        var names = AccountService.UsernameChoices("marie@example.com", new string('a', 100)).ToList();

        Assert.True(names.Count > 5);
        Assert.All(names, name => Assert.InRange(name.Length, 1, AccountService.MaxUsernameLength));
    }
}
