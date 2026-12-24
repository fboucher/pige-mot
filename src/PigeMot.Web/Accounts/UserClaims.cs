using System.Security.Claims;

namespace PigeMot.Web.Accounts;

public static class UserClaims
{
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in."));
}
