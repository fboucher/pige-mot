using System.Security.Claims;

namespace PigeMot.Web.Accounts;

public static class UserClaims
{
    public const string SessionVersion = "session_version";

    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in."));

    /// <summary>Sessions from before versions existed count as version 0, like the accounts of that time.</summary>
    public static int GetSessionVersion(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(SessionVersion), out var version) ? version : 0;
}
