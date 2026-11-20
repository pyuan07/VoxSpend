using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.TransactionExtraction
{
    /// <summary>
    /// Everything the AI needs to know about the user to turn a sentence into transactions.
    /// <see cref="Now"/> is the user's local time, so "yesterday" means the user's yesterday.
    /// </summary>
    public sealed record ExtractionContext(
        DateTimeOffset Now,
        TimeZoneInfo TimeZone,
        CurrencyCode DefaultCurrency,
        IReadOnlyList<CategoryOption> Categories,
        IReadOnlyList<AccountOption> Accounts)
    {
        public AccountOption DefaultAccount =>
            Accounts.FirstOrDefault(a => a.IsDefault) ?? Accounts[0];
    }

    public sealed record CategoryOption(int Id, string Name, string Description, TransactionType Type);

    public sealed record AccountOption(int Id, string Name, bool IsDefault);
}
