using VoxSpend.Core.Services.Assistant;

namespace VoxSpend.Core.Interfaces
{
    /// <summary>Answers a question about the user's own records by letting the AI call fixed, read-only query tools.</summary>
    public interface IAssistantService
    {
        /// <param name="userId">The signed-in user. Every tool is scoped to this id; the model cannot change it.</param>
        /// <param name="question">The user's question, in any language.</param>
        /// <param name="timeZoneId">The user's IANA time zone, used to resolve "this month", "yesterday" and the like.</param>
        /// <exception cref="ArgumentException">The question is empty or too long.</exception>
        /// <exception cref="AssistantUnavailableException">The AI gave no usable reply or needed too many tool calls.</exception>
        /// <exception cref="TimeoutException">The whole question took longer than <c>Assistant:TimeoutSeconds</c>.</exception>
        Task<AssistantAnswer> AskAsync(Guid userId, string question, string? timeZoneId, CancellationToken cancellationToken = default);
    }
}
