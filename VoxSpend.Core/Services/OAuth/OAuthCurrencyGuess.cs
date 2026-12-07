using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.OAuth;

/// <summary>
/// A new OAuth user's first report currency, guessed from what the provider says about them.
/// Only a starting point: onboarding asks every new user to confirm it.
/// </summary>
public static class OAuthCurrencyGuess
{
    /// <summary>The locale's currency, else the country's, else USD.</summary>
    public static CurrencyCode Guess(string? locale, string? countryCode = null) =>
        FromLocale(locale) ?? FromCountry(countryCode) ?? CurrencyCode.USD;

    /// <summary>
    /// Currency for a locale such as "en-GB" or "pt_BR": an exact match first, then the region part
    /// ("en-MY" → MY). Null when the locale says nothing usable.
    /// </summary>
    public static CurrencyCode? FromLocale(string? locale)
    {
        if (string.IsNullOrWhiteSpace(locale))
            return null;

        var normalized = locale.Trim().Replace('_', '-').ToLowerInvariant();
        if (LocaleToCurrency.TryGetValue(normalized, out var exact))
            return exact;

        var dash = normalized.LastIndexOf('-');
        return dash > 0 ? FromCountry(normalized[(dash + 1)..]) : null;
    }

    /// <summary>Currency for an ISO 3166 country code such as "US"; null when unknown.</summary>
    public static CurrencyCode? FromCountry(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
            return null;
        return CountryToCurrency.TryGetValue(countryCode.Trim().ToUpperInvariant(), out var currency) ? currency : null;
    }

    // Languages spoken mainly in one currency area; anything with a region uses the country table
    private static readonly Dictionary<string, CurrencyCode> LocaleToCurrency = new()
    {
        { "de", CurrencyCode.EUR },
        { "fr", CurrencyCode.EUR },
        { "it", CurrencyCode.EUR },
        { "nl", CurrencyCode.EUR },
        { "ja", CurrencyCode.JPY },
        { "ko", CurrencyCode.KRW },
        { "th", CurrencyCode.THB },
        { "vi", CurrencyCode.VND },
        { "ms", CurrencyCode.MYR },
    };

    private static readonly Dictionary<string, CurrencyCode> CountryToCurrency = new()
    {
        { "US", CurrencyCode.USD },
        { "CA", CurrencyCode.CAD },
        { "GB", CurrencyCode.GBP },
        { "AU", CurrencyCode.AUD },
        { "NZ", CurrencyCode.NZD },
        { "IN", CurrencyCode.INR },
        { "SG", CurrencyCode.SGD },
        { "HK", CurrencyCode.HKD },
        { "ZA", CurrencyCode.ZAR },
        { "DE", CurrencyCode.EUR },
        { "FR", CurrencyCode.EUR },
        { "ES", CurrencyCode.EUR },
        { "IT", CurrencyCode.EUR },
        { "PT", CurrencyCode.EUR },
        { "NL", CurrencyCode.EUR },
        { "FI", CurrencyCode.EUR },
        { "IE", CurrencyCode.EUR },
        { "AT", CurrencyCode.EUR },
        { "BE", CurrencyCode.EUR },
        { "PL", CurrencyCode.PLN },
        { "RU", CurrencyCode.RUB },
        { "SE", CurrencyCode.SEK },
        { "NO", CurrencyCode.NOK },
        { "DK", CurrencyCode.DKK },
        { "CZ", CurrencyCode.CZK },
        { "HU", CurrencyCode.HUF },
        { "TR", CurrencyCode.TRY },
        { "JP", CurrencyCode.JPY },
        { "KR", CurrencyCode.KRW },
        { "CN", CurrencyCode.CNY },
        { "TW", CurrencyCode.TWD },
        { "MY", CurrencyCode.MYR },
        { "ID", CurrencyCode.IDR },
        { "PH", CurrencyCode.PHP },
        { "TH", CurrencyCode.THB },
        { "VN", CurrencyCode.VND },
        { "AE", CurrencyCode.AED },
        { "BR", CurrencyCode.BRL },
        { "MX", CurrencyCode.MXN },
        { "AR", CurrencyCode.ARS },
        { "CL", CurrencyCode.CLP },
        { "CO", CurrencyCode.COP },
        { "PE", CurrencyCode.PEN },
    };
}
