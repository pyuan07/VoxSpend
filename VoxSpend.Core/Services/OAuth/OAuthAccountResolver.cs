using System.Security.Cryptography;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// Thrown when an OAuth sign-in must be refused; the message is safe to show to the user.
/// </summary>
public class OAuthSignInRefusedException : InvalidOperationException
{
    public OAuthSignInRefusedException(string message) : base(message) { }
}

/// <summary>
/// Decides which VoxSpend user an OAuth sign-in belongs to. Shared by every provider so the rules
/// that prevent account takeover live in one place:
/// <list type="number">
/// <item>A user already linked to this exact provider identity (provider + provider user id) signs in.</item>
/// <item>An existing user with the same email is linked automatically only when the provider has
/// verified that email. A provider email is not proof of ownership otherwise: any Entra tenant admin
/// can set a work account's mail attribute to an arbitrary address. When we do auto-link, we also
/// disable the account's password and sign out its sessions if VoxSpend never verified the email,
/// because whoever chose that password may not own the mailbox (pre-registration hijack).</item>
/// <item>Otherwise a new user is created, with IsEmailVerified reflecting what the provider said.</item>
/// </list>
/// </summary>
public class OAuthAccountResolver
{
    /// <summary>
    /// Marks a stored password hash as unusable. Values starting with it match no hash format
    /// <see cref="PasswordService"/> accepts, so password login is impossible until the user resets it.
    /// </summary>
    public const string UnusableHashPrefix = "!";

    /// <summary>
    /// A per-account random value in place of a password hash: nobody knows a password for it, and no two
    /// accounts share it. Password sign-in stays impossible until the user sets one via password reset.
    /// </summary>
    public static string CreateUnusablePasswordHash() =>
        UnusableHashPrefix + Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    private readonly IUserService _userService;
    private readonly IRefreshTokenService _refreshTokenService;

    public OAuthAccountResolver(IUserService userService, IRefreshTokenService refreshTokenService)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _refreshTokenService = refreshTokenService ?? throw new ArgumentNullException(nameof(refreshTokenService));
    }

    /// <returns>The user to sign in, and whether it was created by this call.</returns>
    public async Task<(User User, bool IsNewUser)> ResolveAsync(
        OAuthUserInfo info,
        string providerName,
        CurrencyCode? defaultCurrencyForNewUser)
    {
        if (string.IsNullOrWhiteSpace(info.Id))
            throw new InvalidOperationException($"{providerName} did not return a user id");
        if (string.IsNullOrWhiteSpace(info.Email))
            throw new InvalidOperationException($"{providerName} did not return an email address");

        // 1. Already linked to this provider identity
        var linked = await _userService.GetUserByExternalIdAsync(info.Id, providerName);
        if (linked != null)
            return (linked, false);

        // 2. Existing account with the same email
        var existing = await _userService.GetUserByEmailAsync(info.Email);
        if (existing != null)
        {
            var linkedToOtherIdentity = !string.IsNullOrEmpty(existing.ExternalId);
            if (!info.EmailVerified || linkedToOtherIdentity)
            {
                throw new OAuthSignInRefusedException(
                    $"An account with this email already exists. Sign in with your existing method, then link {providerName} from your account settings.");
            }

            if (!existing.IsEmailVerified)
            {
                // The provider just proved mailbox ownership; VoxSpend never did. Lock out whoever set the password.
                existing.PasswordHash = CreateUnusablePasswordHash();
                await _refreshTokenService.RevokeAllForUserAsync(existing.Id);
            }

            existing.ExternalId = info.Id;
            existing.ExternalProvider = providerName;
            existing.IsEmailVerified = true;
            await _userService.UpdateUser(existing);
            return (existing, false);
        }

        // 3. New account
        await _userService.CreateUserAsync(info.Email, info.Name ?? string.Empty, CreateUnusablePasswordHash(), defaultCurrencyForNewUser);
        var created = await _userService.GetUserByEmailAsync(info.Email)
            ?? throw new InvalidOperationException("Failed to create user account");

        created.ExternalId = info.Id;
        created.ExternalProvider = providerName;
        created.IsEmailVerified = info.EmailVerified;
        await _userService.UpdateUser(created);
        return (created, true);
    }
}
