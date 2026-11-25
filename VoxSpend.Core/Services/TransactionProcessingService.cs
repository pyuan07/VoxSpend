using NLog;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Turns what the user said (audio) or typed into draft transactions for them to confirm.
    /// </summary>
    public class TransactionProcessingService : ITransactionProcessingService
    {
        // Older app builds don't send a time zone. They were built for UTC+8 users, so keep that as the fallback.
        private static readonly TimeZoneInfo FallbackTimeZone =
            TimeZoneInfo.CreateCustomTimeZone("UTC+08", TimeSpan.FromHours(8), "UTC+08", "UTC+08");

        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IAiServiceProvider _aiProvider;
        private readonly IVoiceService _voiceService;
        private readonly IUserService _userService;
        private readonly IAccountService _accountService;
        private readonly ICategoryService _categoryService;

        public TransactionProcessingService(
            IAiServiceProvider aiProvider,
            IVoiceService voiceService,
            IUserService userService,
            IAccountService accountService,
            ICategoryService categoryService)
        {
            _aiProvider = aiProvider;
            _voiceService = voiceService;
            _userService = userService;
            _accountService = accountService;
            _categoryService = categoryService;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromSpeechAsync(
            Stream audio, Guid userId, string? language = null, string? timeZoneId = null, AiSelection? ai = null)
        {
            // Pick the AI first so a bad provider choice fails before we pay for transcription
            var extractor = CreateExtractor(ai);

            var result = await _voiceService.ConvertSpeechToTextAsync(audio, language);
            Log.Debug("Transcript status: {Status} ({Length} chars)", result.Status, result.Transcript?.Length ?? 0);

            if (result.Status == SpeechTranscriptionStatus.Error)
                throw new InvalidOperationException(result.ErrorMessage ?? "Speech recognition failed");

            if (result.Status == SpeechTranscriptionStatus.NoSpeech || string.IsNullOrWhiteSpace(result.Transcript))
                throw new InvalidOperationException("Speech not detected");

            var transactions = await ExtractAsync(extractor, result.Transcript, userId, timeZoneId);
            foreach (var transaction in transactions)
            {
                transaction.OriginalVoiceText = result.Transcript;
            }
            return transactions;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromTextAsync(
            string note, Guid userId, string? timeZoneId = null, AiSelection? ai = null)
        {
            if (string.IsNullOrWhiteSpace(note))
                throw new ArgumentException("Text cannot be empty", nameof(note));

            return await ExtractAsync(CreateExtractor(ai), note, userId, timeZoneId);
        }

        private TransactionExtractor CreateExtractor(AiSelection? ai) =>
            new(_aiProvider.Get(ai?.Provider, ai?.Model));

        private async Task<IReadOnlyList<CreateTransactionDto>> ExtractAsync(
            TransactionExtractor extractor, string note, Guid userId, string? timeZoneId)
        {
            var context = await BuildContextAsync(userId, timeZoneId);
            return await extractor.ExtractAsync(note, context);
        }

        private async Task<ExtractionContext> BuildContextAsync(Guid userId, string? timeZoneId)
        {
            var user = await _userService.GetUserByIdAsync(userId);

            var accounts = (await _accountService.GetUserAccountsAsync(userId))
                .Where(a => a.IsActive)
                .Select(a => new AccountOption(a.Id, a.Name, a.IsDefault))
                .ToList();
            if (accounts.Count == 0)
                throw new ValidationException("Please create an account before adding transactions.");

            var categories = (await _categoryService.GetCategoriesAsync(userId))
                .Select(c => new CategoryOption(c.Id, c.Name, c.Description, c.Type))
                .ToList();

            var timeZone = FindTimeZone(timeZoneId);
            var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);

            return new ExtractionContext(now, timeZone, user.DefaultCurrency, categories, accounts);
        }

        private static TimeZoneInfo FindTimeZone(string? timeZoneId)
        {
            if (string.IsNullOrWhiteSpace(timeZoneId))
                return FallbackTimeZone;

            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                Log.Warn(ex, "Unknown time zone from client, using UTC+8");
                return FallbackTimeZone;
            }
        }
    }
}
