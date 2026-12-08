using FluentAssertions;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.OAuth;

[TestFixture]
public class OAuthCurrencyGuessTests
{
    [TestCase("en-GB", null, CurrencyCode.GBP)]
    [TestCase("en-MY", null, CurrencyCode.MYR)]       // region part of the locale
    [TestCase("zh_TW", null, CurrencyCode.TWD)]       // underscore form
    [TestCase("de", null, CurrencyCode.EUR)]          // a language used in one currency area
    [TestCase("en", "SG", CurrencyCode.SGD)]          // the locale says nothing, the country does
    [TestCase("en-XX", "my", CurrencyCode.MYR)]       // unknown region, then the country
    [TestCase(null, null, CurrencyCode.USD)]
    [TestCase("", "ZZ", CurrencyCode.USD)]
    public void Guess(string? locale, string? country, CurrencyCode expected)
    {
        OAuthCurrencyGuess.Guess(locale, country).Should().Be(expected);
    }
}
