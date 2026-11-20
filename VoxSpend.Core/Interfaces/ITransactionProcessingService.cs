using VoxSpend.Core.DTOs;

namespace VoxSpend.Core.Interfaces
{
    public interface ITransactionProcessingService
    {
        /// <param name="timeZoneId">The user's IANA time zone, e.g. "Asia/Kuala_Lumpur". Used to work out "today" and "yesterday".</param>
        Task<IReadOnlyList<CreateTransactionDto>> ExtractFromTextAsync(string note, Guid userId, string? timeZoneId = null);

        Task<IReadOnlyList<CreateTransactionDto>> ExtractFromSpeechAsync(Stream audio, Guid userId, string? language = null, string? timeZoneId = null);
    }
}
