using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces.AI
{
    /// <summary>
    /// The AI a signed-in user's requests go to: their own saved API key when they have one, otherwise the
    /// server's (when <c>AiSettings:AllowServerKeyForUsers</c> is on). Also manages the saved keys.
    /// </summary>
    public interface IUserAiService
    {
        /// <summary>
        /// The service for this user's request. A requested provider uses the user's key for it if saved;
        /// no provider uses the user's default key, else the server default.
        /// </summary>
        Task<IAiService> GetAsync(Guid userId, AiSelection? selection = null);

        Task<UserAiSettingsDto> GetSettingsAsync(Guid userId);

        /// <summary>Checks the key with a tiny request, then stores it encrypted.</summary>
        Task<UserAiKeyDto> SaveKeyAsync(Guid userId, string provider, SaveUserAiKeyDto request);

        Task<bool> DeleteKeyAsync(Guid userId, string provider);

        Task<bool> SetDefaultAsync(Guid userId, string provider);
    }
}
