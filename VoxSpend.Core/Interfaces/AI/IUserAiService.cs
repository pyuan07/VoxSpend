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

        /// <summary>
        /// Whose key and which provider <see cref="GetAsync"/> would use, without building a service: the user's
        /// own key (decrypted) when they have one for the request, else the server's. Used by the direct-audio
        /// pipeline, which calls Gemini itself rather than through an <see cref="IAiService"/>.
        /// </summary>
        /// <exception cref="VoxSpend.Core.Exceptions.AiProviderUnavailableException">
        /// The user has no key of their own and <c>AiSettings:AllowServerKeyForUsers</c> is off, or a saved key can't be decrypted.
        /// </exception>
        Task<UserAiChoice> ResolveAsync(Guid userId, AiSelection? selection = null);

        /// <summary>
        /// Counts one request against the user's daily allowance on the server's key, before any AI is called.
        /// Requests on the user's own key, or with no limit configured, aren't counted. Call
        /// <see cref="AiUsageLease.RefundAsync"/> if the request then fails, so a failure doesn't use up the allowance.
        /// </summary>
        /// <exception cref="VoxSpend.Core.Exceptions.AiDailyLimitExceededException">Today's allowance is used up.</exception>
        Task<AiUsageLease> ReserveAsync(Guid userId, AiSelection? selection = null);

        Task<UserAiSettingsDto> GetSettingsAsync(Guid userId);

        /// <summary>Checks the key with a tiny request, then stores it encrypted.</summary>
        Task<UserAiKeyDto> SaveKeyAsync(Guid userId, string provider, SaveUserAiKeyDto request);

        Task<bool> DeleteKeyAsync(Guid userId, string provider);

        Task<bool> SetDefaultAsync(Guid userId, string provider);
    }

    /// <summary>
    /// The AI a request would use. <see cref="UserApiKey"/> is set only when it is the user's own key; null means the server's.
    /// <see cref="Model"/> null means the provider's configured model. Never log the key.
    /// </summary>
    public sealed record UserAiChoice(string Provider, string? UserApiKey, string? Model)
    {
        public bool IsUserKey => UserApiKey != null;

        public override string ToString() => $"{Provider} ({(IsUserKey ? "user key" : "server key")}, model {Model ?? "default"})";
    }

    /// <summary>One counted AI request (see <see cref="IUserAiService.ReserveAsync"/>). The default value counts nothing.</summary>
    public readonly struct AiUsageLease
    {
        private readonly Func<Task>? _refund;

        public AiUsageLease(Func<Task> refund) => _refund = refund;

        /// <summary>Gives the request back to today's allowance; does nothing when it wasn't counted.</summary>
        public Task RefundAsync() => _refund?.Invoke() ?? Task.CompletedTask;
    }
}
