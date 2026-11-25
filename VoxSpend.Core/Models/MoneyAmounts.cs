using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Models;

/// <summary>
/// The two amounts a transaction can carry: <see cref="Amount"/> in <see cref="Currency"/>, and, for
/// cross-currency transactions, <see cref="OriginalAmount"/> in <see cref="OriginalCurrency"/>.
/// Which one is in the account's currency depends on how the row was created (the transaction form puts
/// the account amount in OriginalAmount; a transfer's incoming leg puts the source amount there), so
/// balance math must pick by currency rather than by field.
/// </summary>
public readonly record struct MoneyAmounts(
    decimal Amount,
    CurrencyCode Currency,
    decimal? OriginalAmount,
    CurrencyCode? OriginalCurrency)
{
    public static MoneyAmounts Of(Transaction t) => new(t.Amount, t.Currency, t.OriginalAmount, t.OriginalCurrency);

    /// <summary>The amount expressed in <paramref name="accountCurrency"/>.</summary>
    public decimal In(CurrencyCode accountCurrency)
    {
        if (Currency == accountCurrency)
            return Amount;

        if (OriginalAmount.HasValue && OriginalCurrency == accountCurrency)
            return OriginalAmount.Value;

        // Neither side is labelled with the account currency (rows created before currencies were tracked
        // consistently): keep the historical rule so reversing such a row undoes exactly what was applied.
        return OriginalAmount ?? Amount;
    }
}
