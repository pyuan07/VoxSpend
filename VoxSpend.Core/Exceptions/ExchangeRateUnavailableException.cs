using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// A transaction in one currency was charged to an account in another, no rate is stored for the pair
    /// and the client sent no account amount. Never converted 1:1: the user is asked for the amount charged.
    /// </summary>
    public class ExchangeRateUnavailableException : ValidationException
    {
        public CurrencyCode From { get; }
        public CurrencyCode To { get; }

        public ExchangeRateUnavailableException(CurrencyCode from, CurrencyCode to)
            : base($"No exchange rate for {from} → {to}. Enter the amount charged to the account.")
        {
            From = from;
            To = to;
        }
    }
}
