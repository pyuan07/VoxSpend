using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.Currency
{
    /// <summary>
    /// Turns the currency a user said ("USD", "美金", "$", "块", null) into a currency code, given the account
    /// paying and the user's report currency. The AI returns what was said verbatim; the rules live here.
    /// </summary>
    public static class CurrencyWords
    {
        /// <summary>The chosen currency, and whether it was a guess the user should check.</summary>
        public readonly record struct Resolved(CurrencyCode Currency, bool Guessed);

        // Currencies whose own name is "dollar": a bare "$" or "dollar" can mean any of them.
        private static readonly HashSet<CurrencyCode> DollarCurrencies = new()
        {
            CurrencyCode.USD, CurrencyCode.SGD, CurrencyCode.HKD, CurrencyCode.TWD, CurrencyCode.AUD,
            CurrencyCode.CAD, CurrencyCode.NZD, CurrencyCode.BND,
        };

        // Currencies people call "元" (yuan): CNY, TWD (新台币), HKD (港元).
        private static readonly HashSet<CurrencyCode> YuanCurrencies = new()
        {
            CurrencyCode.CNY, CurrencyCode.TWD, CurrencyCode.HKD,
        };

        // Words and symbols that name one currency. Keys are lower-case, spaces removed.
        private static readonly Dictionary<string, CurrencyCode> Named = new(StringComparer.Ordinal)
        {
            ["美金"] = CurrencyCode.USD, ["美元"] = CurrencyCode.USD, ["美刀"] = CurrencyCode.USD,
            ["us$"] = CurrencyCode.USD, ["usdollar"] = CurrencyCode.USD, ["usdollars"] = CurrencyCode.USD,
            ["令吉"] = CurrencyCode.MYR, ["马币"] = CurrencyCode.MYR, ["馬幣"] = CurrencyCode.MYR,
            ["ringgit"] = CurrencyCode.MYR, ["rm"] = CurrencyCode.MYR,
            ["新币"] = CurrencyCode.SGD, ["新幣"] = CurrencyCode.SGD, ["新加坡元"] = CurrencyCode.SGD, ["s$"] = CurrencyCode.SGD,
            ["人民币"] = CurrencyCode.CNY, ["人民幣"] = CurrencyCode.CNY, ["rmb"] = CurrencyCode.CNY,
            ["台币"] = CurrencyCode.TWD, ["台幣"] = CurrencyCode.TWD, ["新台币"] = CurrencyCode.TWD, ["新台幣"] = CurrencyCode.TWD,
            ["nt$"] = CurrencyCode.TWD, ["ntd"] = CurrencyCode.TWD,
            ["港币"] = CurrencyCode.HKD, ["港幣"] = CurrencyCode.HKD, ["港元"] = CurrencyCode.HKD, ["hk$"] = CurrencyCode.HKD,
            ["日元"] = CurrencyCode.JPY, ["日圆"] = CurrencyCode.JPY, ["日圓"] = CurrencyCode.JPY, ["日币"] = CurrencyCode.JPY,
            ["日幣"] = CurrencyCode.JPY, ["円"] = CurrencyCode.JPY, ["yen"] = CurrencyCode.JPY,
            ["欧元"] = CurrencyCode.EUR, ["歐元"] = CurrencyCode.EUR, ["euro"] = CurrencyCode.EUR, ["euros"] = CurrencyCode.EUR, ["€"] = CurrencyCode.EUR,
            ["英镑"] = CurrencyCode.GBP, ["英鎊"] = CurrencyCode.GBP, ["pound"] = CurrencyCode.GBP, ["pounds"] = CurrencyCode.GBP, ["£"] = CurrencyCode.GBP,
            ["韩元"] = CurrencyCode.KRW, ["韓元"] = CurrencyCode.KRW, ["won"] = CurrencyCode.KRW, ["₩"] = CurrencyCode.KRW,
            ["泰铢"] = CurrencyCode.THB, ["泰銖"] = CurrencyCode.THB, ["baht"] = CurrencyCode.THB, ["฿"] = CurrencyCode.THB,
            ["澳元"] = CurrencyCode.AUD, ["澳币"] = CurrencyCode.AUD, ["a$"] = CurrencyCode.AUD,
            ["印尼盾"] = CurrencyCode.IDR, ["rupiah"] = CurrencyCode.IDR,
        };

        private static readonly HashSet<string> DollarWords = new(StringComparer.Ordinal) { "$", "dollar", "dollars", "刀", "蚊" };
        private static readonly HashSet<string> YuanWords = new(StringComparer.Ordinal) { "元", "圆", "圓" };
        private static readonly HashSet<string> PlainMoneyWords = new(StringComparer.Ordinal) { "块", "塊", "块钱", "塊錢" };

        public static Resolved Resolve(string? said, CurrencyCode accountCurrency, CurrencyCode reportCurrency)
        {
            var key = Normalize(said);
            if (key.Length == 0)
                return new(accountCurrency, false);

            if (key.Length == 3 && Enum.TryParse<CurrencyCode>(key, ignoreCase: true, out var iso) && Enum.IsDefined(iso))
                return new(iso, false);

            if (Named.TryGetValue(key, out var named))
                return new(named, false);

            // "块" is just "money": the paying account's currency
            if (PlainMoneyWords.Contains(key))
                return new(accountCurrency, false);

            return ResolveAmbiguous(key, accountCurrency, reportCurrency);
        }

        /// <summary>Words that fit several currencies ("$", "元", "¥"), or none we know: pick one and say whether it was a guess.</summary>
        private static Resolved ResolveAmbiguous(string key, CurrencyCode accountCurrency, CurrencyCode reportCurrency)
        {
            if (DollarWords.Contains(key))
            {
                if (DollarCurrencies.Contains(accountCurrency))
                    return new(accountCurrency, false);
                return new(DollarCurrencies.Contains(reportCurrency) ? reportCurrency : CurrencyCode.USD, true);
            }

            if (YuanWords.Contains(key))
                return new(accountCurrency, !YuanCurrencies.Contains(accountCurrency));

            // "¥" is both yen and yuan
            if (key == "¥" || key == "￥")
            {
                if (accountCurrency is CurrencyCode.JPY or CurrencyCode.CNY)
                    return new(accountCurrency, false);
                return new(CurrencyCode.JPY, true);
            }

            // Something we don't recognise: the account's currency, flagged
            return new(accountCurrency, true);
        }

        private static string Normalize(string? said) =>
            string.IsNullOrWhiteSpace(said)
                ? string.Empty
                : new string(said.Trim().ToLowerInvariant().Where(c => !char.IsWhiteSpace(c) && c != '.').ToArray());
    }
}
