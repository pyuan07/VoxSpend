using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>Persistence for users' own AI provider keys (stored encrypted).</summary>
    public interface IUserAiCredentialRepository
    {
        Task<List<UserAiCredential>> GetForUserAsync(Guid userId);

        /// <summary>
        /// Inserts or replaces the user's key for <see cref="UserAiCredential.Provider"/> and, when
        /// <paramref name="makeDefault"/> is true, makes it the only default one. One save.
        /// </summary>
        Task<UserAiCredential> UpsertAsync(UserAiCredential credential, bool makeDefault);

        /// <summary>Deletes the user's key for the provider; returns false if there was none.</summary>
        Task<bool> DeleteAsync(Guid userId, string provider);

        /// <summary>Makes the provider's key the default; returns false if the user has no key for it.</summary>
        Task<bool> SetDefaultAsync(Guid userId, string provider);
    }
}
