using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.AudioPipeline;
using VoxSpend.Core.Services.Currency;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Turns what the user said (audio) or typed into draft transactions for them to confirm.
    /// </summary>
    public class TransactionProcessingService : ITransactionProcessingService
    {
        private readonly IUserAiService _userAi;
        private readonly IUserService _userService;
        private readonly IAccountService _accountService;
        private readonly ICategoryService _categoryService;
        private readonly ITransactionCurrencyConverter? _currencyConverter;
        private readonly IAudioPipelineService _audioPipeline;

        /// <param name="audioPipeline">Which pipeline handles recordings (<c>AudioPipeline:Provider</c>); null = legacy only.</param>
        public TransactionProcessingService(
            IUserAiService userAi,
            IVoiceService voiceService,
            IUserService userService,
            IAccountService accountService,
            ICategoryService categoryService,
            ITransactionCurrencyConverter? currencyConverter = null,
            IAudioPipelineService? audioPipeline = null)
        {
            _currencyConverter = currencyConverter;
            _audioPipeline = audioPipeline ?? new AudioPipelineService(userAi, voiceService);
            _userAi = userAi;
            _userService = userService;
            _accountService = accountService;
            _categoryService = categoryService;
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromSpeechAsync(
            Stream audio, Guid userId, string? language = null, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null,
            string? mimeType = null, CancellationToken cancellationToken = default)
        {
            // Pick the AI / pipeline first so a bad provider choice fails before we pay for transcription
            using var plan = await _audioPipeline.PlanAsync(userId, ai);
            var lease = await _userAi.ReserveAsync(userId, ai);
            try
            {
                // Load the user once for both their voice language fallback and extraction context
                var user = await _userService.GetUserByIdAsync(userId);
                if (string.IsNullOrWhiteSpace(language))
                    language = user?.VoiceLanguage;

                var input = await AudioInput.ReadAsync(audio, mimeType, language, cancellationToken);
                // Loaded once, when the pipeline first needs it (legacy: after transcription), and reused for the preview
                Task<ExtractionContext>? contextTask = null;
                Task<ExtractionContext> LoadContext() => contextTask ??= LoadContextAsync(userId, timeZoneId, accountId, user);
                var result = await _audioPipeline.RunAsync(plan, input, LoadContext, cancellationToken);

                await PreviewConversionsAsync(result.Drafts, await LoadContext());
                foreach (var transaction in result.Drafts)
                {
                    transaction.OriginalVoiceText = result.Transcript;
                }
                return result.Drafts;
            }
            catch
            {
                await lease.RefundAsync();
                throw;
            }
        }

        public async Task<IReadOnlyList<CreateTransactionDto>> ExtractFromTextAsync(
            string note, Guid userId, string? timeZoneId = null, AiSelection? ai = null, int? accountId = null)
        {
            if (string.IsNullOrWhiteSpace(note))
                throw new ArgumentException("Text cannot be empty", nameof(note));

            var extractor = await CreateExtractorAsync(userId, ai);
            var lease = await _userAi.ReserveAsync(userId, ai);
            try
            {
                return await ExtractAsync(extractor, note, userId, timeZoneId, accountId);
            }
            catch
            {
                await lease.RefundAsync();
                throw;
            }
        }

        private async Task<TransactionExtractor> CreateExtractorAsync(Guid userId, AiSelection? ai) =>
            new(await _userAi.GetAsync(userId, ai));

        private async Task<ExtractionContext> LoadContextAsync(Guid userId, string? timeZoneId, int? accountId, Data.Entities.User? user) =>
            (await BuildContextAsync(userId, timeZoneId, user)) with { PreferredAccountId = accountId };

        private async Task<IReadOnlyList<CreateTransactionDto>> ExtractAsync(
            TransactionExtractor extractor, string note, Guid userId, string? timeZoneId, int? accountId, Data.Entities.User? user = null)
        {
            var context = await LoadContextAsync(userId, timeZoneId, accountId, user);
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
