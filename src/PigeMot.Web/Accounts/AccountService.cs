using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PigeMot.Web.Data;
using PigeMot.Web.Game;

namespace PigeMot.Web.Accounts;

/// <summary>Creates accounts and checks passwords. The messages it returns are shown to the admin.</summary>
public class AccountService(DataApiClient dataApi, IPasswordHasher<User> hasher, IOptions<CoinOptions> coins)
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
        if (password.Length < MinPasswordLength)
        {
            return $"Le mot de passe doit avoir au moins {MinPasswordLength} caractères.";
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
        if (user is null)
        {
            // Do the same work as for a real account, so that timing does not reveal who exists.
            hasher.HashPassword(NoUser, password);
            return null;
        }
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            return null;
        }
        return new(new ClaimsIdentity(
            [
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme));
    }

    private static string NormalizeName(string username) => username.Trim().Normalize().ToUpperInvariant();
}
