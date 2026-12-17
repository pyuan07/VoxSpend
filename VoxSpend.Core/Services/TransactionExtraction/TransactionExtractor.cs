using NLog;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces.AI;

namespace VoxSpend.Core.Services.TransactionExtraction
{
    /// <summary>
    /// Asks the AI to read a note and returns the transactions in it, ready to show the user for confirmation.
    /// Kept free of database access so the evaluation suite can run it with a fixed context.
    /// </summary>
    public class TransactionExtractor
    {
        private const float Temperature = 0f;
        private const int MaxTokens = 4096;

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();
        private readonly IAiService _ai;

        public TransactionExtractor(IAiService ai)
        {
            _ai = ai;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractAsync(
            string note, ExtractionContext context, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(note))
                return Array.Empty<CreateTransactionDto>();

            var prompt = TransactionExtractionPrompt.Build(context);

            // The AI service returns null when the reply is not valid JSON (or the call failed). One retry fixes most of these.
            var response = await _ai.ProcessAsync<ExtractionResponse>(note, prompt, Temperature, MaxTokens, cancellationToken)
                ?? await RetryAsync();

            async Task<ExtractionResponse?> RetryAsync()
            {
                // An aborted request must not pay for a second call.
                cancellationToken.ThrowIfCancellationRequested();
                return await _ai.ProcessAsync<ExtractionResponse>(note, prompt, Temperature, MaxTokens, cancellationToken);
            }

            if (response == null)
            {
                Log.Warn("AI returned no usable JSON for the note after a retry");
                return Array.Empty<CreateTransactionDto>();
            }

            return response.Transactions
                .Select(extracted => ExtractedTransactionMapper.ToCreateDto(extracted, context))
                .OfType<CreateTransactionDto>()
                .ToList();
        }
    }
}
