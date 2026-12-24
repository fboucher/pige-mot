using PigeMot.Web;

namespace PigeMot.Tests;

public class AppVersionTests
{
    [Theory]
    [InlineData("1.2.0+0123456789abcdef", "v1.2.0+01234")]
    [InlineData("1.2.0-beta.1+0123456789abcdef", "v1.2.0-beta.1+01234")]
    [InlineData("1.2.0", "v1.2.0")]
    [InlineData("1.2.0+", "v1.2.0")]
    [InlineData(null, "v0.0.0")]
    public void Shows_the_version_and_a_short_commit(string? informational, string expected) =>
        Assert.Equal(expected, AppVersion.Format(informational));

    [Fact]
    public void The_app_has_a_version() => Assert.NotEqual("v0.0.0", AppVersion.Display);
}
