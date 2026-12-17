using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Interfaces
{
    public interface ITransactionProcessingService
    {
        /// <param name="timeZoneId">The user's IANA time zone, e.g. "Asia/Kuala_Lumpur". Used to work out "today" and "yesterday".</param>
        /// <param name="ai">Optional AI provider / model for this request; null uses <c>AiSettings:DefaultProvider</c>.</param>
        /// <param name="accountId">The account picked in the add sheet ("Pay with"): used for items that name no account.</param>
        Task<IReadOnlyList<CreateTransactionDto>> ExtractFromTextAsync(string note, Guid userId, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null);

        /// <param name="mimeType">The recording's Content-Type (e.g. "audio/webm; codecs=opus"); the direct-audio pipeline needs it.</param>
        Task<IReadOnlyList<CreateTransactionDto>> ExtractFromSpeechAsync(Stream audio, Guid userId, string? language = null, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null, string? mimeType = null, CancellationToken cancellationToken = default);
    }
}
