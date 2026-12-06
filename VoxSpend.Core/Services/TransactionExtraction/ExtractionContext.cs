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

        /// <summary>The account picked in the add sheet ("Pay with"); used when the user names none.</summary>
        public int? PreferredAccountId { get; init; }

        /// <summary>Account used when the note names none: the one picked in the sheet, else the default.</summary>
        public AccountOption FallbackAccount =>
            Accounts.FirstOrDefault(a => a.Id == PreferredAccountId) ?? DefaultAccount;

        /// <summary>The account's own currency; <see cref="DefaultCurrency"/> (the report currency) when unknown.</summary>
        public CurrencyCode CurrencyOf(AccountOption account) => account.Currency ?? DefaultCurrency;
    }

    public sealed record CategoryOption(int Id, string Name, string Description, TransactionType Type);

    public sealed record AccountOption(int Id, string Name, bool IsDefault, CurrencyCode? Currency = null);
}
