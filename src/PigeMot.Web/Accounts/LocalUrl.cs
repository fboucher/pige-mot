namespace PigeMot.Web.Accounts;

public static class LocalUrl
{
    /// <summary>
    /// Returns the address when it is a path of this site, or else the home page,
    /// so that a crafted link cannot send the player elsewhere.
    /// </summary>
    public static string OrHome(string? url) =>
        url is ['/', ..] && !url.StartsWith("//") && !url.Contains('\\') && !url.Any(char.IsControl) ? url : "/";
}
