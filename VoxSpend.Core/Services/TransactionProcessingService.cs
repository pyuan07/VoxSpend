using NLog;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Currency;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Turns what the user said (audio) or typed into draft transactions for them to confirm.
    /// </summary>
    public class TransactionProcessingService : ITransactionProcessingService
    {
        private static readonly Logger Log = LogManager.GetCurrentClassLogger();

        private readonly IUserAiService _userAi;
        private readonly IVoiceService _voiceService;
        private readonly IUserService _userService;
        private readonly IAccountService _accountService;
        private readonly ICategoryService _categoryService;
        private readonly ITransactionCurrencyConverter? _currencyConverter;

        public TransactionProcessingService(
            IUserAiService userAi,
            IVoiceService voiceService,
            IUserService userService,
            IAccountService accountService,
            ICategoryService categoryService,
            ITransactionCurrencyConverter? currencyConverter = null)
        {
            _currencyConverter = currencyConverter;
            _userAi = userAi;
            _voiceService = voiceService;
            _userService = userService;
            _accountService = accountService;
            _categoryService = categoryService;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromSpeechAsync(
            Stream audio, Guid userId, string? language = null, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null)
        {
            // Pick the AI first so a bad provider choice fails before we pay for transcription
            var extractor = await CreateExtractorAsync(userId, ai);

            // Load the user once for both their voice language fallback and extraction context
            var user = await _userService.GetUserByIdAsync(userId);
            if (string.IsNullOrWhiteSpace(language))
                language = user?.VoiceLanguage;

            var result = await _voiceService.ConvertSpeechToTextAsync(audio, language);
            Log.Debug("Transcript status: {Status} ({Length} chars)", result.Status, result.Transcript?.Length ?? 0);

            if (result.Status == SpeechTranscriptionStatus.Error)
                throw new InvalidOperationException(result.ErrorMessage ?? "Speech recognition failed");

            if (result.Status == SpeechTranscriptionStatus.NoSpeech || string.IsNullOrWhiteSpace(result.Transcript))
                throw new InvalidOperationException(SpeechTranscriptionResult.NoSpeechMessage);

            var transactions = await ExtractAsync(extractor, result.Transcript, userId, timeZoneId, accountId, user);
            foreach (var transaction in transactions)
            {
                transaction.OriginalVoiceText = result.Transcript;
            }
            return transactions;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromTextAsync(
            string note, Guid userId, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null)
        {
            if (string.IsNullOrWhiteSpace(note))
                throw new ArgumentException("Text cannot be empty", nameof(note));

            return await ExtractAsync(await CreateExtractorAsync(userId, ai), note, userId, timeZoneId, accountId);
        }

        private async Task<TransactionExtractor> CreateExtractorAsync(Guid userId, AiSelection? ai) =>
            new(await _userAi.GetAsync(userId, ai));

        private async Task<IReadOnlyList<CreateTransactionDto>> ExtractAsync(
            TransactionExtractor extractor, string note, Guid userId, string? timeZoneId, int? accountId, Data.Entities.User? user = null)
        {
            var context = (await BuildContextAsync(userId, timeZoneId, user)) with { PreferredAccountId = accountId };
            var drafts = await extractor.ExtractAsync(note, context);
            await PreviewConversionsAsync(drafts, context);
            return drafts;
        }

        /// <summary>
        /// Shows the user, before saving, what each foreign-currency draft will take from its account.
        /// No stored rate: left empty, so the app asks for the amount charged instead of guessing 1:1.
        /// </summary>
        private async Task PreviewConversionsAsync(IReadOnlyList<CreateTransactionDto> drafts, ExtractionContext context)
        {
            if (_currencyConverter == null)
                return;
            foreach (var draft in drafts)
            {
                var account = context.Accounts.FirstOrDefault(a => a.Id == draft.AccountId);
                if (account == null)
                    continue;
                try
                {
                    var side = await _currencyConverter.ResolveAsync(draft.Amount, draft.Currency, context.CurrencyOf(account), draft.Date,
                        null, null, null);
                    draft.OriginalAmount = side.OriginalAmount;
                    draft.OriginalCurrency = side.OriginalCurrency;
                    draft.ExchangeRate = side.ExchangeRate;
                }
                catch (ExchangeRateUnavailableException)
                {
                    // the client shows "amount charged to <account>" as a required field
                }
            }
        }

        private async Task<ExtractionContext> BuildContextAsync(Guid userId, string? timeZoneId, Data.Entities.User? preloadedUser = null)
        {
            var user = preloadedUser ?? await _userService.GetUserByIdAsync(userId)
                ?? throw new EntityNotFoundException("User not found.");

            var accounts = (await _accountService.GetUserAccountsAsync(userId))
                .Where(a => a.IsActive)
                .Select(a => new AccountOption(a.Id, a.Name, a.IsDefault,
                    Enum.TryParse<Data.Enums.CurrencyCode>(a.Currency, ignoreCase: true, out var currency) ? currency : null))
                .ToList();
            if (accounts.Count == 0)
                throw new ValidationException("Please create an account before adding transactions.");

            var categories = (await _categoryService.GetCategoriesAsync(userId))
                .Select(c => new CategoryOption(c.Id, c.Name, c.Description, c.Type))
                .ToList();

            var timeZone = UserTimeZone.Find(timeZoneId);
            var now = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone);

            return new ExtractionContext(now, timeZone, user.DefaultCurrency, categories, accounts);
        }
    }
}
