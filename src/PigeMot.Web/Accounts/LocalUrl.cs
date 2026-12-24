namespace PigeMot.Web.Accounts;

public static class LocalUrl
{
    /// <summary>
    /// Returns the address when it is a path of this site, or else the home page,
    /// so that a crafted link cannot send the player elsewhere.
    /// </summary>
    public static string OrHome(string? url) =>
        url is ['/', ..] && !url.StartsWith("//") && !url.Contains('\\') && !url.Any(char.IsControl) ? url : "/";

    /// <summary>
    /// Keeps the path and the query. Behind a proxy that is not trusted, the app does not know that the player
    /// uses HTTPS, and a redirect to a full address would send them to plain HTTP.
    /// </summary>
    public static string WithoutHost(string url) => new Uri(url).PathAndQuery;

    /// <summary>The sign-in page, which leads to <paramref name="returnUrl"/> afterwards.</summary>
    public static string SignInPage(string googleResult, string? returnUrl) =>
        $"/connexion?google={googleResult}&ReturnUrl={Uri.EscapeDataString(OrHome(returnUrl))}";
}
