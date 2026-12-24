using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;
using PigeMot.Web.Data;

namespace PigeMot.Web.Accounts;

/// <summary>
/// Sessions last for months, so this checks now and then that the account still exists
/// with the same role, and signs the user out when it does not.
/// </summary>
public class SessionValidator(DataApiClient dataApi, IMemoryCache cache, ILogger<SessionValidator> logger)
    : CookieAuthenticationEvents
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal!.GetUserId();
        string? role;
        try
        {
            role = await cache.GetOrCreateAsync($"role:{userId}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CheckInterval;
                return (await dataApi.GetUserAsync(userId))?.Role;
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // A short database outage must not cost the player their session.
            logger.LogWarning(ex, "Could not check the account of a signed-in user.");
            return;
        }

        if (role is null || role != context.Principal!.FindFirstValue(ClaimTypes.Role))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }
}
