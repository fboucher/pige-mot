using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;
using PigeMot.Web.Data;

namespace PigeMot.Web.Accounts;

/// <summary>
/// Sessions last for months, so this checks now and then that the account still exists,
/// is not blocked, and has the same role and session version, and signs the user out when it does not.
/// </summary>
public class SessionValidator(DataApiClient dataApi, IMemoryCache cache, ILogger<SessionValidator> logger)
    : CookieAuthenticationEvents
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes(1);

    public static string CacheKey(Guid userId) => $"account:{userId}";

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var userId = context.Principal!.GetUserId();
        User? user;
        try
        {
            user = await cache.GetOrCreateAsync(CacheKey(userId), async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CheckInterval;
                return await dataApi.GetUserAsync(userId);
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // A short database outage must not cost the player their session.
            logger.LogWarning(ex, "Could not check the account of a signed-in user.");
            return;
        }

        if (user is null or { Blocked: true }
            || user.Role != context.Principal!.FindFirstValue(ClaimTypes.Role)
            || user.SessionVersion != context.Principal!.GetSessionVersion())
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync();
        }
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.RedirectUri = LocalUrl.WithoutHost(context.RedirectUri);
        return base.RedirectToLogin(context);
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.RedirectUri = LocalUrl.WithoutHost(context.RedirectUri);
        return base.RedirectToAccessDenied(context);
    }
}
