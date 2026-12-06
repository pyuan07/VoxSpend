using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Interfaces
{
    public interface IUserService
    {
        Task<User?> GetUserByIdAsync(Guid userId);
        Task<User?> GetUserByEmailAsync(string email);
        Task<User?> GetUserByExternalIdAsync(string externalId, string provider);
        Task LinkExternalLoginAsync(Guid userId, string provider, string providerUserId);
        Task UnlinkAllExternalLoginsAsync(Guid userId);

        /// <summary>
        /// Runs <paramref name="operation"/> in one database transaction (joins an open one), so several
        /// user-service writes commit or roll back together.
        /// </summary>
        Task<TResult> ExecuteInTransactionAsync<TResult>(Func<Task<TResult>> operation);
        /// <summary>Whether a user already has this username (case-insensitive, as CreateUserAsync checks it).</summary>
        Task<bool> IsUsernameTakenAsync(string username);
        Task<User> CreateUserAsync(string email, string username, string passwordHash, CurrencyCode? defaultCurrency);
        /// <param name="voiceLanguage">Null leaves it unchanged; "auto" clears it (server default); else an app code from SpeechLanguages.</param>
        Task<bool> UpdateUserProfileAsync(Guid userId, CurrencyCode defaultCurrency, string defaultLanguage, string? voiceLanguage = null);

        /// <summary>Marks the first-run onboarding as done (idempotent: keeps the first completion time).</summary>
        Task CompleteOnboardingAsync(Guid userId);
        Task<bool> UpdateUser(User user);
    }
}
