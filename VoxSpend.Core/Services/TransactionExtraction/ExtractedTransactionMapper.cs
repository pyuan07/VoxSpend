using System.Globalization;
using VoxSpend.Core.DTOs;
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

        /// <summary>Returns null when the AI gave no usable amount.</summary>
        public static CreateTransactionDto? ToCreateDto(ExtractedTransaction extracted, ExtractionContext context)
        {
            if (extracted.Amount is not { } amount || amount == 0)
                return null;

            var type = string.Equals(extracted.Type, "income", StringComparison.OrdinalIgnoreCase)
                ? TransactionType.Income
                : TransactionType.Expense;
            var category = PickCategory(extracted.CategoryId, type, context);

            return new CreateTransactionDto
            {
                Amount = Math.Abs(amount),
                Type = type,
                CategoryId = category?.Id ?? 0,
                AccountId = PickAccountId(extracted.AccountId, context),
                Currency = ParseCurrency(extracted.Currency) ?? context.DefaultCurrency,
                Date = ToLocalDateTime(extracted.Date, extracted.Time, context),
                Description = Truncate(FirstNonEmpty(extracted.Description, category?.Name, "Transaction"), MaxDescriptionLength),
                Notes = Truncate(extracted.Notes?.Trim() ?? string.Empty, MaxNotesLength),
                ProcessedText = extracted.SourceText,
                IsVoiceGenerated = true,
                Confidence = extracted.Confidence is { } c ? Math.Clamp(c, 0, 1) : null,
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

        private static int PickAccountId(int? accountId, ExtractionContext context)
        {
            var named = context.Accounts.FirstOrDefault(a => a.Id == accountId);
            return (named ?? context.DefaultAccount).Id;
        }

        private static CurrencyCode? ParseCurrency(string? code) =>
            Enum.TryParse<CurrencyCode>(code?.Trim(), ignoreCase: true, out var currency) && Enum.IsDefined(currency)
                ? currency
                : null;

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
