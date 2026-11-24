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
    private const string RESET_TOKEN_CACHE_PREFIX = "pwreset_";
    private const char SALT_SEPARATOR = ':';
    private const int TOKEN_EXPIRY_MINUTES = 30;

    // Password requirements
    private const int MIN_PASSWORD_LENGTH = 8;
    private const int MAX_PASSWORD_LENGTH = 128;

    public PasswordService(
        IUserService userService,
        ICacheService cacheService,
        IEmailSender emailSender,
        IRefreshTokenService refreshTokenService,
        IConfiguration configuration)
    {
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
        _refreshTokenService = refreshTokenService ?? throw new ArgumentNullException(nameof(refreshTokenService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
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
        return true;
    }

    public async Task<bool> ForgotPasswordAsync(string email)
    {
        // Find the user with the given email
        var user = await _userService.GetUserByEmailAsync(email);

        if (user == null)
        {
            // For security reasons, don't tell the client that the email doesn't exist
            // Just return true as if we sent an email
            return true;
        }

        var resetToken = GenerateSecureToken();
        
        // Store token in cache with expiration
        await _cacheService.SetAsync(RESET_TOKEN_CACHE_PREFIX + resetToken, user.Email, TimeSpan.FromMinutes(TOKEN_EXPIRY_MINUTES));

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

        var email = await _cacheService.GetAsync<string>(RESET_TOKEN_CACHE_PREFIX + token);
        if (string.IsNullOrEmpty(email))
        {
            return false; // Token not found or expired
        }

        // Find the user with the given email
        var user = await _userService.GetUserByEmailAsync(email);

        if (user == null)
        {
            return false;
        }

        // Validate new password
        var validation = ValidatePassword(newPassword);
        if (!validation.IsValid)
        {
            throw new ArgumentException($"Password does not meet requirements: {string.Join(", ", validation.ErrorMessages)}");
        }

        // Update the password
        string passwordHash = CreatePasswordHash(newPassword);
        user.PasswordHash = passwordHash;

        await _userService.UpdateUser(user);
        
        // Remove the token from cache after successful password reset
        await _cacheService.RemoveAsync(RESET_TOKEN_CACHE_PREFIX + token);

        // Anyone holding an old session is signed out
        await _refreshTokenService.RevokeAllForUserAsync(user.Id);
        
        return true;
    }

    public string CreatePasswordHash(string password)
    {
        if (string.IsNullOrEmpty(password))
            throw new ArgumentException("Password cannot be null or empty");

        using var hmac = new HMACSHA512();
        string salt = Convert.ToBase64String(hmac.Key);
        string hash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
        return $"{salt}{SALT_SEPARATOR}{hash}";
    }

    public bool VerifyPasswordHash(string password, string storedHashWithSalt)
    {
        if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(storedHashWithSalt))
            return false;

        // Split the stored value to extract salt and hash
        var parts = storedHashWithSalt.Split(SALT_SEPARATOR);
        if (parts.Length != 2)
            return false;

        string storedSalt = parts[0];
        string storedHash = parts[1];

        byte[] saltBytes;
        try
        {
            saltBytes = Convert.FromBase64String(storedSalt);
        }
        catch
        {
            return false;
        }

        using var hmac = new HMACSHA512(saltBytes);
        var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
        return computedHash == storedHash;
    }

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