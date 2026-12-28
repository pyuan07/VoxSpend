using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services;

/// <summary>
/// Service for password management with security best practices
/// </summary>
public class PasswordService : IPasswordService
{
    private readonly IUserService _userService;
    private readonly ICacheService _cacheService;
    private readonly IEmailSender _emailSender;
    private readonly IRefreshTokenService _refreshTokenService;
    private readonly IConfiguration _configuration;
    private readonly TimeProvider _timeProvider;
    private const string RESET_TOKEN_CACHE_PREFIX = "pwreset_";
    private const string RESET_USER_LATEST_PREFIX = "pwreset_latest_";
    private const char SALT_SEPARATOR = ':';
    private const int TOKEN_EXPIRY_MINUTES = 30;

    // PBKDF2-HMAC-SHA512, OWASP 2023 recommended work factor
    private const string PBKDF2_PREFIX = "PBKDF2";
    private const int PBKDF2_ITERATIONS = 210_000;
    private const int PBKDF2_SALT_SIZE = 16;
    private const int PBKDF2_HASH_SIZE = 64;

    // Password requirements
    private const int MIN_PASSWORD_LENGTH = 8;
    private const int MAX_PASSWORD_LENGTH = 128;

    private sealed record PasswordResetEntry(string Email, DateTimeOffset ExpiresAtUtc);

    public PasswordService(
        IUserService userService,
        ICacheService cacheService,
        IEmailSender emailSender,
        IRefreshTokenService refreshTokenService,
        IConfiguration configuration,
        TimeProvider? timeProvider = null)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
        _refreshTokenService = refreshTokenService ?? throw new ArgumentNullException(nameof(refreshTokenService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _userService.GetUserByIdAsync(userId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }

        if (!VerifyPasswordHash(currentPassword, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid current password");
        }

        // Validate new password
        var validation = ValidatePassword(newPassword);
        if (!validation.IsValid)
        {
            throw new ArgumentException($"Password does not meet requirements: {string.Join(", ", validation.ErrorMessages)}");
        }

        // Ensure new password is different from current
        if (VerifyPasswordHash(newPassword, user.PasswordHash))
        {
            throw new ArgumentException("New password must be different from current password");
        }

        // Create new password hash
        string passwordHash = CreatePasswordHash(newPassword);
        user.PasswordHash = passwordHash;

        await _userService.UpdateUser(user);

        // Invalidate any outstanding password-reset token and sign out every old session
        await InvalidateExistingResetTokenAsync(user.Id);
        await _refreshTokenService.RevokeAllForUserAsync(user.Id);
        return true;
    }

    public async Task<bool> ForgotPasswordAsync(string email)
    {
        // Find the user with the given email
        var user = await _userService.GetUserByEmailAsync(email);

        // Demo accounts have no mailbox to send to
        if (user == null || Demo.DemoAccounts.IsDemo(user.Email))
        {
            // For security reasons, don't tell the client that the email doesn't exist
            // Just return true as if we sent an email
            return true;
        }

        await InvalidateExistingResetTokenAsync(user.Id);

        var resetToken = GenerateSecureToken();
        var tokenHash = HashResetToken(resetToken);
        var expiry = TimeSpan.FromMinutes(TOKEN_EXPIRY_MINUTES);
        var entry = new PasswordResetEntry(user.Email, _timeProvider.GetUtcNow().Add(expiry));

        // Store hashed token in cache with fixed absolute expiration and track latest hash for invalidation
        await _cacheService.SetAsync(RESET_TOKEN_CACHE_PREFIX + tokenHash, entry, expiry);
        await _cacheService.SetAsync(RESET_USER_LATEST_PREFIX + user.Id, tokenHash, expiry);

        var frontendUrl = (_configuration["App:FrontendUrl"] ?? _configuration["FRONTEND_URL"] ?? "http://localhost:5173").TrimEnd('/');
        var resetLink = $"{frontendUrl}/reset-password?token={WebUtility.UrlEncode(resetToken)}";

        await _emailSender.SendAsync(
            user.Email,
            "Reset your VoxSpend password",
            $"<p>We received a request to reset your VoxSpend password.</p>" +
            $"<p><a href=\"{resetLink}\">Reset your password</a> (valid for {TOKEN_EXPIRY_MINUTES} minutes).</p>" +
            "<p>If you didn't ask for this, you can ignore this email.</p>");

        return true;
    }

    public async Task<bool> ResetPasswordAsync(string token, string newPassword)
    {
        // Check if token exists in cache and retrieve associated email
        if (string.IsNullOrEmpty(token))
        {
            return false;
        }

        var tokenHash = HashResetToken(token);
        var tokenKey = RESET_TOKEN_CACHE_PREFIX + tokenHash;
        var entry = await _cacheService.GetAsync<PasswordResetEntry>(tokenKey);
        if (entry == null || string.IsNullOrEmpty(entry.Email) || entry.ExpiresAtUtc <= _timeProvider.GetUtcNow())
        {
            await _cacheService.RemoveAsync(tokenKey);
            return false; // Token not found or expired
        }

        // Remove immediately to narrow concurrent single-use reuse before hashing
        await _cacheService.RemoveAsync(tokenKey);

        // Validate new password before DB lookups; restore token with only its remaining TTL
        var validation = ValidatePassword(newPassword);
        if (!validation.IsValid)
        {
            var remaining = entry.ExpiresAtUtc - _timeProvider.GetUtcNow();
            if (remaining > TimeSpan.Zero)
            {
                await _cacheService.SetAsync(tokenKey, entry, remaining);
            }
            throw new ArgumentException($"Password does not meet requirements: {string.Join(", ", validation.ErrorMessages)}");
        }

        // Find the user with the given email
        var user = await _userService.GetUserByEmailAsync(entry.Email);
        if (user == null)
        {
            return false;
        }

        // Hash before opening transaction
        string passwordHash = CreatePasswordHash(newPassword);

        await _userService.ExecuteInTransactionAsync(async () =>
        {
            user.PasswordHash = passwordHash;

            // Following the emailed link proves mailbox ownership. If the email was never verified, a
            // provider identity linked to this account may belong to someone else who signed up with this
            // address first (e.g. a work account with a spoofed mail attribute), so unlink it.
            if (!user.IsEmailVerified)
            {
                await _userService.UnlinkAllExternalLoginsAsync(user.Id);
                user.IsEmailVerified = true;
            }

            await _userService.UpdateUser(user);
            await _refreshTokenService.RevokeAllForUserAsync(user.Id);
            return true;
        });

        await InvalidateExistingResetTokenAsync(user.Id);
        return true;
    }

    private async Task InvalidateExistingResetTokenAsync(Guid userId)
    {
        var latestKey = RESET_USER_LATEST_PREFIX + userId;
        var previousTokenHash = await _cacheService.GetAsync<string>(latestKey);
        if (!string.IsNullOrEmpty(previousTokenHash))
        {
            await _cacheService.RemoveAsync(RESET_TOKEN_CACHE_PREFIX + previousTokenHash);
        }
        await _cacheService.RemoveAsync(latestKey);
    }

    private static string HashResetToken(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public string CreatePasswordHash(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be null or empty");

        var salt = RandomNumberGenerator.GetBytes(PBKDF2_SALT_SIZE);
        var hash = Pbkdf2(password, salt, PBKDF2_ITERATIONS, PBKDF2_HASH_SIZE);

        // Self-describing format so the work factor can be raised later without breaking stored hashes
        return string.Join(SALT_SEPARATOR,
            PBKDF2_PREFIX, PBKDF2_ITERATIONS, Convert.ToBase64String(salt), Convert.ToBase64String(hash));
    }

    public bool VerifyPasswordHash(string password, string storedHashWithSalt)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHashWithSalt))
            return false;

        var parts = storedHashWithSalt.Split(SALT_SEPARATOR);
        try
        {
            // Current format: PBKDF2:<iterations>:<salt>:<hash>
            if (parts.Length == 4 && parts[0] == PBKDF2_PREFIX)
            {
                if (!int.TryParse(parts[1], out var iterations) || iterations <= 0)
                    return false;

                var expected = Convert.FromBase64String(parts[3]);
                if (expected.Length == 0)
                    return false;

                var actual = Pbkdf2(password, Convert.FromBase64String(parts[2]), iterations, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }

            // Legacy format: <hmacKey>:<HMACSHA512 hash>. Still accepted so existing users can sign in;
            // AuthService upgrades it to PBKDF2 on the next successful login (see NeedsRehash).
            if (parts.Length == 2)
            {
                using var hmac = new HMACSHA512(Convert.FromBase64String(parts[0]));
                var actual = hmac.ComputeHash(Encoding.UTF8.GetBytes(password));
                return CryptographicOperations.FixedTimeEquals(actual, Convert.FromBase64String(parts[1]));
            }
        }
        catch (FormatException)
        {
            // Corrupt base64 in the stored value
        }

        return false;
    }

    public bool NeedsRehash(string storedHashWithSalt)
    {
        if (string.IsNullOrEmpty(storedHashWithSalt))
            return true;

        var parts = storedHashWithSalt.Split(SALT_SEPARATOR);
        return parts.Length != 4
               || parts[0] != PBKDF2_PREFIX
               || !int.TryParse(parts[1], out var iterations)
               || iterations < PBKDF2_ITERATIONS;
    }

    private static byte[] Pbkdf2(string password, byte[] salt, int iterations, int length) =>
        Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, iterations, HashAlgorithmName.SHA512, length);

    public PasswordValidationResult ValidatePassword(string password)
    {
        var result = new PasswordValidationResult
        {
            IsValid = true,
            ErrorMessages = new List<string>()
        };

        if (string.IsNullOrEmpty(password))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password is required");
            return result;
        }

        // Check length
        if (password.Length < MIN_PASSWORD_LENGTH)
        {
            result.IsValid = false;
            result.ErrorMessages.Add($"Password must be at least {MIN_PASSWORD_LENGTH} characters long");
        }

        if (password.Length > MAX_PASSWORD_LENGTH)
        {
            result.IsValid = false;
            result.ErrorMessages.Add($"Password must not exceed {MAX_PASSWORD_LENGTH} characters");
        }

        // Check for at least one uppercase letter
        if (!Regex.IsMatch(password, @"[A-Z]"))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password must contain at least one uppercase letter");
        }

        // Check for at least one lowercase letter
        if (!Regex.IsMatch(password, @"[a-z]"))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password must contain at least one lowercase letter");
        }

        // Check for at least one digit
        if (!Regex.IsMatch(password, @"[0-9]"))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password must contain at least one number");
        }

        // Check for at least one special character
        if (!Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\?]"))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password must contain at least one special character");
        }

        // Check for common weak passwords
        var commonPasswords = new[]
        {
            "password", "123456", "password123", "admin", "qwerty",
            "letmein", "welcome", "monkey", "dragon", "password1"
        };

        if (commonPasswords.Contains(password.ToLowerInvariant()))
        {
            result.IsValid = false;
            result.ErrorMessages.Add("Password is too common and easily guessable");
        }

        // Calculate strength score
        result.StrengthScore = CalculatePasswordStrength(password);

        return result;
    }

    #region Private Methods

    private static string GenerateSecureToken()
    {
        using var rng = RandomNumberGenerator.Create();
        var tokenBytes = new byte[64];
        rng.GetBytes(tokenBytes);
        return Convert.ToBase64String(tokenBytes);
    }

    private static int CalculatePasswordStrength(string password)
    {
        int score = 0;

        // Length bonus
        if (password.Length >= 8) score += 10;
        if (password.Length >= 12) score += 10;
        if (password.Length >= 16) score += 10;

        // Character variety bonus
        if (Regex.IsMatch(password, @"[a-z]")) score += 10; // lowercase
        if (Regex.IsMatch(password, @"[A-Z]")) score += 10; // uppercase
        if (Regex.IsMatch(password, @"[0-9]")) score += 10; // numbers
        if (Regex.IsMatch(password, @"[!@#$%^&*()_+\-=\[\]{};':""\\|,.<>\?]")) score += 15; // special chars

        // Pattern penalties
        if (Regex.IsMatch(password, @"(.)\1{2,}")) score -= 10; // repeating characters
        if (Regex.IsMatch(password, @"(012|123|234|345|456|567|678|789|890|abc|bcd|cde|def|efg|fgh|ghi|hij|ijk|jkl|klm|lmn|mno|nop|opq|pqr|qrs|rst|stu|tuv|uvw|vwx|wxy|xyz)")) score -= 15; // sequential

        // Bonus for mixed case with numbers and symbols
        if (Regex.IsMatch(password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%^&*])")) score += 15;

        return Math.Max(0, Math.Min(100, score));
    }

    #endregion
}