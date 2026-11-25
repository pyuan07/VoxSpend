using System.Globalization;
using System.Text.Json;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.Assistant
{
    /// <summary>A whole-day date range in the user's time zone, plus the UTC instants used to query it.</summary>
    public sealed record DateRange(DateOnly From, DateOnly To, DateTimeOffset StartUtc, DateTimeOffset EndUtcExclusive)
    {
        public static DateRange Create(DateOnly from, DateOnly to, TimeZoneInfo timeZone) =>
            new(from, to, StartOfDayUtc(from, timeZone), StartOfDayUtc(to.AddDays(1), timeZone));

        private static DateTimeOffset StartOfDayUtc(DateOnly day, TimeZoneInfo timeZone)
        {
            var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
            // A few zones skip midnight when daylight saving starts; the day then begins an hour later
            if (timeZone.IsInvalidTime(local))
                local = local.AddHours(1);
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, timeZone), TimeSpan.Zero);
        }
    }

    /// <summary>
    /// Strict reader for the <c>args</c> object of a tool request. Every value the model sends is checked here;
    /// anything unexpected (unknown key, wrong type, out-of-range value) throws <see cref="AssistantToolException"/>.
    /// </summary>
    public sealed class AssistantToolArgs
    {
        public const string DateFormat = "yyyy-MM-dd";
        public const int MaxRangeDays = 3 * 366;

        // Keeps day arithmetic and UTC conversion away from DateOnly.MinValue / MaxValue
        private const int MinYear = 1900;
        private const int MaxYear = 2200;

        private readonly JsonElement _args;

        private AssistantToolArgs(JsonElement args) => _args = args;

        public static AssistantToolArgs Parse(JsonElement? args, IReadOnlyCollection<string> allowedKeys)
        {
            if (args is null || args.Value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
                return new AssistantToolArgs(JsonDocument.Parse("{}").RootElement);

            if (args.Value.ValueKind != JsonValueKind.Object)
                throw new AssistantToolException("args must be a JSON object.");

            // The unknown names are model text, so they are not echoed back (the message is also logged)
            if (args.Value.EnumerateObject().Any(p => !allowedKeys.Contains(p.Name)))
                throw new AssistantToolException($"Unknown argument. Allowed: {string.Join(", ", allowedKeys)}.");

            return new AssistantToolArgs(args.Value);
        }

        public DateRange GetRange(string fromKey, string toKey, TimeZoneInfo timeZone)
        {
            var from = GetDate(fromKey);
            var to = GetDate(toKey);
            if (to < from)
                throw new AssistantToolException($"{toKey} must not be before {fromKey}.");
            if (to.DayNumber - from.DayNumber >= MaxRangeDays)
                throw new AssistantToolException($"The date range may cover at most {MaxRangeDays} days.");
            return DateRange.Create(from, to, timeZone);
        }

        public string? GetText(string key, int maxLength)
        {
            if (!TryGet(key, out var value))
                return null;
            if (value.ValueKind != JsonValueKind.String)
                throw new AssistantToolException($"{key} must be a string.");

            var text = value.GetString()!.Trim();
            if (text.Length > maxLength)
                throw new AssistantToolException($"{key} must be at most {maxLength} characters.");
            return text.Length == 0 ? null : text;
        }

        public int GetInt(string key, int min, int max, int fallback)
        {
            if (!TryGet(key, out var value))
                return fallback;
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
                throw new AssistantToolException($"{key} must be a whole number.");
            if (number < min || number > max)
                throw new AssistantToolException($"{key} must be between {min} and {max}.");
            return number;
        }

        /// <summary>"expense", "income", or null when not given. Transfers between the user's own accounts are never counted.</summary>
        public TransactionType? GetFlow(string key)
        {
            var text = GetText(key, 10);
            return text?.ToLowerInvariant() switch
            {
                null => null,
                "expense" => TransactionType.Expense,
                "income" => TransactionType.Income,
                _ => throw new AssistantToolException($"{key} must be \"expense\" or \"income\"."),
            };
        }

        private DateOnly GetDate(string key)
        {
            if (!TryGet(key, out var value) || value.ValueKind != JsonValueKind.String)
                throw new AssistantToolException($"{key} is required, as a {DateFormat} string.");
            if (!DateOnly.TryParseExact(value.GetString(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                throw new AssistantToolException($"{key} must be a date in {DateFormat} format.");
            if (date.Year is < MinYear or > MaxYear)
                throw new AssistantToolException($"{key} must be between {MinYear} and {MaxYear}.");
            return date;
        }

        private bool TryGet(string key, out JsonElement value) =>
            _args.TryGetProperty(key, out value) && value.ValueKind != JsonValueKind.Null;
    }
}
