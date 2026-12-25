using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;

namespace PigeMot.Web.Accounts;

/// <summary>Google sign-in, open to anyone with a Google account. It is off until a client id is configured.</summary>
public static class GoogleSignIn
{
    public const string Path = "/connexion/google";

    // The two reasons that can come back in the sign-in page's address.
    public const string Refused = "refuse";
    public const string Failed = "echec";

    private const string EmailVerified = "email_verified";

    public static bool IsEnabled(IConfiguration configuration) => !string.IsNullOrEmpty(configuration["Google:ClientId"]);

    public static AuthenticationBuilder AddGoogleSignIn(this AuthenticationBuilder authentication, IConfiguration configuration)
    {
        if (!IsEnabled(configuration))
        {
            return authentication;
        }
        return authentication.AddGoogle(options =>
        {
            configuration.GetSection("Google").Bind(options);
            options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            options.CallbackPath = "/connexion/google/retour";
            // Google comes back with a plain link, for which Lax is enough. The default needs HTTPS.
            options.CorrelationCookie.SameSite = SameSiteMode.Lax;
            options.ClaimActions.MapJsonKey(EmailVerified, "email_verified");
            options.Events.OnTicketReceived = UseOwnAccountAsync;
            options.Events.OnRemoteFailure = context =>
            {
                Logger(context.HttpContext).LogWarning(context.Failure, "A Google sign-in did not complete.");
                context.Response.Redirect(LocalUrl.SignInPage(Failed, context.Properties?.RedirectUri));
                context.HandleResponse();
                return Task.CompletedTask;
            };
        });
    }

    public static void MapGoogleSignIn(this WebApplication app)
    {
        if (IsEnabled(app.Configuration))
        {
            app.MapGet(Path, (string? returnUrl) => Results.Challenge(
                new() { RedirectUri = LocalUrl.OrHome(returnUrl) }, [GoogleDefaults.AuthenticationScheme]));
        }
    }

    /// <summary>Replaces the Google identity with the player's own account, or refuses it.</summary>
    private static async Task UseOwnAccountAsync(TicketReceivedContext context)
    {
        ClaimsPrincipal? user = null;
        var reason = Refused;
        var email = context.Principal?.FindFirstValue(ClaimTypes.Email);
        if (email is not null && bool.TryParse(context.Principal!.FindFirstValue(EmailVerified), out var verified) && verified)
        {
            try
            {
                user = await context.HttpContext.RequestServices.GetRequiredService<AccountService>()
                    .SignInWithGoogleAsync(email, context.Principal!.FindFirstValue(ClaimTypes.Name));
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                Logger(context.HttpContext).LogError(ex, "Could not check the email of a Google account.");
                reason = Failed;
            }
        }

        if (user is null)
        {
            context.Response.Redirect(LocalUrl.SignInPage(reason, context.Properties?.RedirectUri));
            context.HandleResponse();
            return;
        }
        context.Principal = user;
        // As long-lived as with a password. Google's own expiry must not shorten it.
        context.Properties = new() { IsPersistent = true, RedirectUri = context.Properties?.RedirectUri };
    }

    private static ILogger Logger(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GoogleSignIn));
}
