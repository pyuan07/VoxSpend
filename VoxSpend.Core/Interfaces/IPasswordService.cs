namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Service for password management operations
/// </summary>
public interface IPasswordService
{
    /// <summary>
    /// Changes user's password after validating current password
    /// </summary>
    /// <param name="userId">User ID</param>
    /// <param name="currentPassword">Current password</param>
    /// <param name="newPassword">New password</param>
    /// <returns>True if password was changed successfully</returns>
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);

    /// <summary>
    /// Initiates password reset by generating and storing a reset token
    /// </summary>
    /// <param name="email">User's email address</param>
    /// <returns>True if reset token was generated (always true for security)</returns>
    Task<bool> ForgotPasswordAsync(string email);

    /// <summary>
    /// Resets password using a valid reset token
    /// </summary>
    /// <param name="token">Reset token</param>
    /// <param name="newPassword">New password</param>
    /// <returns>True if password was reset successfully</returns>
    Task<bool> ResetPasswordAsync(string token, string newPassword);

    /// <summary>
    /// Creates a secure password hash with salt
    /// </summary>
    /// <param name="password">Plain text password</param>
    /// <returns>Hashed password with salt</returns>
    string CreatePasswordHash(string password);

    /// <summary>
    /// Verifies a password against stored hash
    /// </summary>
    /// <param name="password">Plain text password</param>
    /// <param name="storedHashWithSalt">Stored password hash with salt</param>
    /// <returns>True if password matches</returns>
    bool VerifyPasswordHash(string password, string storedHashWithSalt);

    /// <summary>
    /// True when a stored hash uses an outdated scheme or work factor and should be
    /// re-created once the password has been verified.
    /// </summary>
    bool NeedsRehash(string storedHashWithSalt);

    /// <summary>
    /// Validates password complexity requirements
    /// </summary>
    /// <param name="password">Password to validate</param>
    /// <returns>Validation result with any error messages</returns>
    PasswordValidationResult ValidatePassword(string password);
}

/// <summary>
/// Result of password validation
/// </summary>
public class PasswordValidationResult
{
    /// <summary>
    /// Whether password meets all requirements
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// List of validation error messages
    /// </summary>
    public List<string> ErrorMessages { get; set; } = new();

    /// <summary>
    /// Password strength score (0-100)
    /// </summary>
    public int StrengthScore { get; set; }
}