using PigeMot.Web.Accounts;

namespace PigeMot.Tests;

public class LocalUrlTests
{
    [Theory]
    [InlineData("/", "/")]
    [InlineData("/archives/2026-12-24?a=b", "/archives/2026-12-24?a=b")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("archives", "/")]
    [InlineData("https://example.com/", "/")]
    [InlineData("//example.com/", "/")]
    [InlineData("/\\example.com/", "/")]
    [InlineData("/\t/example.com/", "/")]
    [InlineData("javascript:alert(1)", "/")]
    public void Only_a_path_of_this_site_is_followed(string? url, string expected) =>
        Assert.Equal(expected, LocalUrl.OrHome(url));

    [Fact]
    public void A_redirect_keeps_its_path_and_query_but_not_the_scheme_and_host() =>
        Assert.Equal("/connexion?ReturnUrl=%2Farchives", LocalUrl.WithoutHost("http://game.test/connexion?ReturnUrl=%2Farchives"));

    [Theory]
    [InlineData("/archives?a=b", "/connexion?google=echec&ReturnUrl=%2Farchives%3Fa%3Db")]
    [InlineData("https://example.com/", "/connexion?google=echec&ReturnUrl=%2F")]
    [InlineData(null, "/connexion?google=echec&ReturnUrl=%2F")]
    public void A_failed_Google_sign_in_remembers_the_page_asked_for(string? returnUrl, string expected) =>
        Assert.Equal(expected, LocalUrl.SignInPage(GoogleSignIn.Failed, returnUrl));
}
