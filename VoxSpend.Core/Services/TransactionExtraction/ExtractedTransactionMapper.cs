using System.Globalization;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Services.Currency;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.TransactionExtraction
{
    /// <summary>
    /// Turns what the AI returned into a <see cref="CreateTransactionDto"/> the app can save,
    /// fixing anything the model got wrong instead of trusting it.
    /// </summary>
    public static class ExtractedTransactionMapper
    {
        private const int MaxDescriptionLength = 200;
        private const int MaxNotesLength = 500;
        private static readonly TimeSpan DefaultTimeOfDay = new(12, 0, 0);

        /// <summary>Below the app's "please check" threshold (0.7), so a guessed currency is flagged on the draft.</summary>
        internal const double GuessedCurrencyConfidence = 0.6;

        /// <summary>Returns null when the AI gave no usable amount.</summary>
        public static CreateTransactionDto? ToCreateDto(ExtractedTransaction extracted, ExtractionContext context)
        {
            if (extracted.Amount is not { } amount || amount == 0)
                return null;

            var type = string.Equals(extracted.Type, "income", StringComparison.OrdinalIgnoreCase)
                ? TransactionType.Income
                : TransactionType.Expense;
            var category = PickCategory(extracted.CategoryId, type, context);
            var account = PickAccount(extracted.AccountId, context);
            // What the user said ("USD", "美金", "$", "块" or nothing) → a currency; the account decides when unsaid
            var currency = CurrencyWords.Resolve(extracted.Currency, context.CurrencyOf(account), context.DefaultCurrency);
            var confidence = extracted.Confidence is { } c ? Math.Clamp(c, 0, 1) : (double?)null;
            if (currency.Guessed)
                confidence = Math.Min(confidence ?? 1, GuessedCurrencyConfidence);

            return new CreateTransactionDto
            {
                Amount = Math.Abs(amount),
                Type = type,
                CategoryId = category?.Id ?? 0,
                AccountId = account.Id,
                Currency = currency.Currency,
                Date = ToLocalDateTime(extracted.Date, extracted.Time, context),
                Description = Truncate(FirstNonEmpty(extracted.Description, category?.Name, "Transaction"), MaxDescriptionLength),
                Notes = Truncate(extracted.Notes?.Trim() ?? string.Empty, MaxNotesLength),
                ProcessedText = extracted.SourceText,
                IsVoiceGenerated = true,
                Confidence = confidence,
            };
        }

        private static CategoryOption? PickCategory(int? categoryId, TransactionType type, ExtractionContext context)
        {
            var sameType = context.Categories.Where(c => c.Type == type).ToList();

            return sameType.FirstOrDefault(c => c.Id == categoryId)
                ?? sameType.FirstOrDefault(c => c.Name.StartsWith("Other", StringComparison.OrdinalIgnoreCase))
                ?? sameType.FirstOrDefault()
                ?? context.Categories.FirstOrDefault();
        }

        private static AccountOption PickAccount(int? accountId, ExtractionContext context) =>
            context.Accounts.FirstOrDefault(a => a.Id == accountId) ?? context.FallbackAccount;

        private static DateTimeOffset ToLocalDateTime(string? date, string? time, ExtractionContext context)
        {
            var day = DateTime.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDay)
                ? parsedDay
                : context.Now.Date;
            var timeOfDay = TimeSpan.TryParseExact(time, @"hh\:mm", CultureInfo.InvariantCulture, out var parsedTime)
                ? parsedTime
                : DefaultTimeOfDay;

            var local = DateTime.SpecifyKind(day + timeOfDay, DateTimeKind.Unspecified);
            return new DateTimeOffset(local, context.TimeZone.GetUtcOffset(local));
        }

        private static string FirstNonEmpty(params string?[] values) =>
            values.First(v => !string.IsNullOrWhiteSpace(v))!.Trim();

        private static string Truncate(string value, int maxLength) =>
            value.Length <= maxLength ? value : value[..maxLength];
    }
}
