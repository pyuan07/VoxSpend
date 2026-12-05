using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.Currency
{
    /// <summary>
    /// The account side of a transaction: what the account balance moves by when the transaction is in
    /// another currency. Field meanings follow the transaction form: <c>OriginalAmount</c> in
    /// <c>OriginalCurrency</c> (= the account's currency), <c>ExchangeRate</c> = units of the paid currency
    /// per 1 unit of the account currency, so account amount = amount / rate.
    /// </summary>
    public readonly record struct AccountSide(decimal? OriginalAmount, CurrencyCode? OriginalCurrency, decimal? ExchangeRate, DateTimeOffset? RateFetchedAt)
    {
        public static readonly AccountSide None = new(null, null, null, null);
    }

    public interface ITransactionCurrencyConverter
    {
        /// <summary>The account's currency; throws <see cref="ValidationException"/> when it isn't the user's account.</summary>
        Task<CurrencyCode> GetAccountCurrencyAsync(int accountId, Guid userId);

        /// <summary>
        /// Fills in the account amount for a transaction paid in <paramref name="currency"/>:
        /// nothing when it is the account's currency; the client's figure when it gave one in the account's
        /// currency; otherwise <paramref name="amount"/> converted at the stored rate for the transaction's date.
        /// Throws <see cref="ExchangeRateUnavailableException"/> rather than converting 1:1.
        /// </summary>
        Task<AccountSide> ResolveAsync(decimal amount, CurrencyCode currency, CurrencyCode accountCurrency, DateTimeOffset date,
            decimal? originalAmount, CurrencyCode? originalCurrency, decimal? exchangeRate);
    }

    public class TransactionCurrencyConverter : ITransactionCurrencyConverter
    {
        private readonly IAccountService _accounts;
        private readonly ICurrencyRateService _rates;

        public TransactionCurrencyConverter(IAccountService accounts, ICurrencyRateService rates)
        {
            _accounts = accounts;
            _rates = rates;
        }

        public async Task<CurrencyCode> GetAccountCurrencyAsync(int accountId, Guid userId)
        {
            var account = await _accounts.GetAccountByIdAsync(accountId, userId)
                ?? throw new ValidationException($"Account with ID {accountId} does not exist or does not belong to the user");
            return account.Currency;
        }

        public async Task<AccountSide> ResolveAsync(decimal amount, CurrencyCode currency, CurrencyCode accountCurrency, DateTimeOffset date,
            decimal? originalAmount, CurrencyCode? originalCurrency, decimal? exchangeRate)
        {
            if (currency == accountCurrency)
                return AccountSide.None;

            // The client already knows what the account was charged (the form, an edited draft, the bank statement)
            if (originalCurrency == accountCurrency && originalAmount is > 0)
            {
                var given = Math.Abs(originalAmount.Value);
                var rate = exchangeRate is > 0 ? exchangeRate : ImpliedRate(amount, given);
                return new AccountSide(given, accountCurrency, rate, null);
            }

            var day = DateOnly.FromDateTime(date.UtcDateTime);
            var quote = await _rates.GetRateOnAsync(accountCurrency.ToString(), currency.ToString(), day);
            if (quote == null || quote.Rate <= 0)
                throw new ExchangeRateUnavailableException(currency, accountCurrency);

            var accountAmount = Math.Round(Math.Abs(amount) / quote.Rate, DecimalPlaces(accountCurrency), MidpointRounding.AwayFromZero);
            return new AccountSide(accountAmount, accountCurrency, Math.Round(quote.Rate, 8), quote.FetchedAt);
        }

        /// <summary>Currencies with no minor unit in everyday use.</summary>
        /// <summary>Transaction-currency units per account-currency unit, from the two amounts; null when nothing was spent.</summary>
        private static decimal? ImpliedRate(decimal amount, decimal accountAmount) =>
            amount == 0 ? null : Math.Round(Math.Abs(amount) / accountAmount, 8);

        internal static int DecimalPlaces(CurrencyCode currency) => currency switch
        {
            CurrencyCode.JPY or CurrencyCode.KRW or CurrencyCode.VND or CurrencyCode.IDR or CurrencyCode.CLP
                or CurrencyCode.ISK or CurrencyCode.UGX or CurrencyCode.PYG => 0,
            _ => 2,
        };
    }
}
