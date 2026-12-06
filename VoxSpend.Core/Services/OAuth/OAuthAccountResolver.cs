using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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

    /// <summary>
    /// Whether the user has a password they can sign in with. False for <see cref="CreateUnusablePasswordHash"/>
    /// values and for the legacy shared "DISABLED" placeholder that older OAuth accounts may still hold.
    /// </summary>
    public static bool HasUsablePassword(string? passwordHash) =>
        !string.IsNullOrEmpty(passwordHash)
        && !passwordHash.StartsWith(UnusableHashPrefix, StringComparison.Ordinal)
        && passwordHash != "DISABLED";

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

        // 2 and 3 write the user, its sessions and the link separately; commit them together so a failure
        // can't leave a user changed (password disabled, email verified) or created without its link.
        try
        {
            return await _userService.ExecuteInTransactionAsync(
                () => LinkOrCreateAsync(info, providerName, defaultCurrencyForNewUser));
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            // A concurrent first sign-in with the same identity or email won the unique index.
            throw new OAuthSignInRefusedException($"{providerName} sign-in could not be completed. Please try again.");
        }
    }

    /// <summary>Longest username the Users table takes (UserConfiguration: HasMaxLength(100)).</summary>
    private const int MaxUsernameLength = 100;

    /// <summary>
    /// The provider's display name, or the email's local part when there is none. Names are not unique
    /// ("John Smith"), so a taken one gets a short random suffix instead of failing the sign-up.
    /// </summary>
    internal async Task<string> ChooseUsernameAsync(OAuthUserInfo info)
    {
        var preferred = info.Name?.Trim();
        if (string.IsNullOrEmpty(preferred))
            preferred = info.Email.Split('@')[0].Trim();
        if (string.IsNullOrEmpty(preferred))
            preferred = "user";

        const int suffixLength = 5; // "-" + 4 hex digits
        preferred = preferred[..Math.Min(preferred.Length, MaxUsernameLength - suffixLength)];
        if (!await _userService.IsUsernameTakenAsync(preferred))
            return preferred;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = $"{preferred}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(2)).ToLowerInvariant()}";
            if (!await _userService.IsUsernameTakenAsync(candidate))
                return candidate;
        }

        // Practically unreachable; a 128-bit suffix can't collide.
        return $"{preferred[..Math.Min(preferred.Length, MaxUsernameLength - 33)]}-{Guid.NewGuid():N}";
    }

    private static bool IsUniqueViolation(Exception ex) => ex switch
    {
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => true,
        InvalidOperationException { InnerException: DbUpdateException inner } => IsUniqueViolation(inner),
        _ => false
    };

    private async Task<(User User, bool IsNewUser)> LinkOrCreateAsync(
        OAuthUserInfo info,
        string providerName,
        CurrencyCode? defaultCurrencyForNewUser)
    {
        // 2. Existing account with the same email
        var existing = await _userService.GetUserByEmailAsync(info.Email);
        if (existing != null)
        {
            var linkedToOtherIdentity = existing.ExternalLogins.Any();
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

            existing.IsEmailVerified = true;
            await _userService.UpdateUser(existing);
            await _userService.LinkExternalLoginAsync(existing.Id, providerName, info.Id);
            return (existing, false);
        }

        // 3. New account
        var username = await ChooseUsernameAsync(info);
        await _userService.CreateUserAsync(info.Email, username, CreateUnusablePasswordHash(), defaultCurrencyForNewUser);
        var created = await _userService.GetUserByEmailAsync(info.Email)
            ?? throw new InvalidOperationException("Failed to create user account");

        created.IsEmailVerified = info.EmailVerified;
        await _userService.UpdateUser(created);
        await _userService.LinkExternalLoginAsync(created.Id, providerName, info.Id);
        return (created, true);
    }
}
