using System.Globalization;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Web.Accounts;

/// <summary>Creates accounts and checks passwords. The messages it returns are shown to the admin.</summary>
public class AccountService(DataApiClient dataApi, IPasswordHasher<User> hasher, IOptions<CoinOptions> coins, IMemoryCache cache)
{
    public const int MinPasswordLength = 8;
    public const int MaxUsernameLength = 40;

    // The hasher does not use the user, but its interface asks for one.
    private static readonly User NoUser = new(Guid.Empty, "", "", "", "", 0);

    /// <summary>Creates an account and returns null, or returns the reason why it was refused.</summary>
    public async Task<string?> CreateAsync(string username, string password, string role)
    {
        username = username.Trim().Normalize();
        if (username.Length is 0 or > MaxUsernameLength)
        {
            return $"Le nom d'utilisateur doit avoir de 1 à {MaxUsernameLength} caractères.";
        }
        if (CheckLength(password) is { } passwordError)
        {
            return passwordError;
        }
        if (role is not (Roles.Player or Roles.Admin))
        {
            return "Ce rôle n'existe pas.";
        }

        var user = new User(
            Guid.NewGuid(), username, NormalizeName(username), hasher.HashPassword(NoUser, password), role, coins.Value.Start);
        return await dataApi.TryCreateUserAsync(user)
            ? null
            : $"Le nom d'utilisateur « {username} » est déjà pris.";
    }

    /// <summary>Returns the signed-in identity, or null when the username or password is wrong.</summary>
    public async Task<ClaimsPrincipal?> CheckPasswordAsync(string username, string password)
    {
        var user = await dataApi.GetUserByNameAsync(NormalizeName(username));
        if (user is null || user.PasswordHash == "" || user.Blocked)
        {
            // Do the same work as for a real account, so that timing does not reveal who exists.
            hasher.HashPassword(NoUser, password);
            return null;
        }
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }
        return CreatePrincipal(user);
    }

    /// <summary>
    /// Sets a new password, signs the user out everywhere and returns null, or returns the reason
    /// why it was refused. Progress and coins do not change.
    /// </summary>
    public async Task<string?> ResetPasswordAsync(Guid userId, string password)
    {
        if (CheckLength(password) is { } error)
        {
            return error;
        }
        if (await dataApi.GetUserAsync(userId) is not { } user)
        {
            return "Ce compte n'existe plus.";
        }
        await dataApi.UpdatePasswordAsync(userId, hasher.HashPassword(user, password), user.SessionVersion + 1);
        cache.Remove(SessionValidator.CacheKey(userId));
        return null;
    }

    /// <summary>
    /// Returns the identity a Google account signs in as, and creates a player account for a new
    /// one. Returns null when the account is blocked. The email must be one that Google verified.
    /// </summary>
    public async Task<ClaimsPrincipal?> SignInWithGoogleAsync(string email, string? name)
    {
        email = NormalizeEmail(email);
        var user = await dataApi.GetAllowedEmailAsync(email) is { } known
            ? await dataApi.GetUserAsync(known.UserId)
            : await RegisterAsync(email, name);
        return user is { Blocked: false } ? CreatePrincipal(user) : null;
    }

    /// <summary>Stops an account from signing in, or lets it again. Blocking also signs it out everywhere.</summary>
    public async Task SetBlockedAsync(Guid userId, bool blocked)
    {
        await dataApi.SetBlockedAsync(userId, blocked);
        cache.Remove(SessionValidator.CacheKey(userId));
    }

    private async Task<User> RegisterAsync(string email, string? name)
    {
        // The id comes from the email, so that two sign-ins at the same moment make one account, and
        // so that an address the admin removed finds its progress again.
        var id = GoogleUserId(email);
        foreach (var username in UsernameChoices(email, name))
        {
            if (await dataApi.GetUserAsync(id) is { } existing)
            {
                return await LinkAsync(email, existing);
            }
            // No password hash: this account only signs in with Google.
            var user = new User(id, username, NormalizeName(username), "", Roles.Player, coins.Value.Start);
            if (await dataApi.TryCreateUserAsync(user))
            {
                return await LinkAsync(email, user);
            }
        }
        throw new HttpRequestException("Could not create an account for a Google address.");
    }

    private async Task<User> LinkAsync(string email, User user)
    {
        // Does nothing when another sign-in has just done it.
        await dataApi.TryCreateAllowedEmailAsync(new(email, user.Id));
        return user;
    }

    public static Guid GoogleUserId(string email) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes("google:" + NormalizeEmail(email))).AsSpan(0, 16));

    /// <summary>The names to try for a new account, because two people can have the same one.</summary>
    public static IEnumerable<string> UsernameChoices(string email, string? name)
    {
        var chosen = string.IsNullOrWhiteSpace(name) ? email.Split('@')[0] : name;
        chosen = chosen.Trim().Normalize();
        // Room is left for the number.
        const int Room = MaxUsernameLength - 8;
        if (chosen.Length > Room)
        {
            chosen = chosen[..(char.IsHighSurrogate(chosen[Room - 1]) ? Room - 1 : Room)].TrimEnd();
        }
        yield return chosen;
        for (var number = 2; number <= 5; number++)
        {
            yield return $"{chosen} {number}";
        }
        for (var attempt = 0; attempt < 5; attempt++)
        {
            yield return $"{chosen} {Random.Shared.Next(1000, 1_000_000)}";
        }
    }

    /// <summary>Lets a Google account sign in as a user. Returns null, or the reason why it was refused.</summary>
    public async Task<string?> AllowEmailAsync(string email, Guid userId)
    {
        email = NormalizeEmail(email);
        if (email.Length > 254 || !MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
        {
            return "Cette adresse n'est pas valide.";
        }
        if (await dataApi.GetUserAsync(userId) is null)
        {
            return "Choisissez un compte.";
        }
        return await dataApi.TryCreateAllowedEmailAsync(new(email, userId))
            ? null
            : $"L'adresse « {email} » est déjà reliée à un compte.";
    }

    /// <summary>Unlinks a Google address from its account, and signs that account out everywhere.</summary>
    public async Task RemoveEmailAsync(AllowedEmail email)
    {
        await dataApi.DeleteAllowedEmailAsync(email.Email);
        if (await dataApi.GetUserAsync(email.UserId) is { } user)
        {
            await dataApi.UpdateSessionVersionAsync(user.Id, user.SessionVersion + 1);
            cache.Remove(SessionValidator.CacheKey(user.Id));
        }
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static ClaimsPrincipal CreatePrincipal(User user) => new(new ClaimsIdentity(
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, user.Role),
            new(UserClaims.SessionVersion, user.SessionVersion.ToString(CultureInfo.InvariantCulture)),
        ],
        CookieAuthenticationDefaults.AuthenticationScheme));

    private static string? CheckLength(string password) => password.Length < MinPasswordLength
        ? $"Le mot de passe doit avoir au moins {MinPasswordLength} caractères."
        : null;

    private static string NormalizeName(string username) => username.Trim().Normalize().ToUpperInvariant();
}
