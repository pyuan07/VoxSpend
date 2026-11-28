using FluentAssertions;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a voice request names its language as an app code ("cn"), a locale ("zh-TW") or "auto".
/// Every provider must read it the same way, and "auto" / unknown codes use VoiceSettings:DefaultLanguage.
/// </summary>
[TestFixture]
public class SpeechLanguagesTests
{
    [TestCase("en", "en")]
    [TestCase("EN", "en")]
    [TestCase("en-US", "en")]
    [TestCase("cn", "cn")]
    [TestCase("zh-CN", "cn")]
    [TestCase("zh_cn", "cn")]
    [TestCase("zh", "cn")]
    [TestCase("zh-Hans", "cn")]
    [TestCase("tw", "tw")]
    [TestCase("zh-TW", "tw")]
    [TestCase(" zh-tw ", "tw")]
    [TestCase("zh-Hant", "tw")]
    public void Normalize_KnownCodesAndLocales(string input, string expected)
    {
        SpeechLanguages.Normalize(input).Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("auto")]
    [TestCase("ja")]
    [TestCase("../en")]
    public void Normalize_EmptyAutoOrUnsupported_IsNull(string? input)
    {
        SpeechLanguages.Normalize(input).Should().BeNull();
    }

    [TestCase("en", "en-US")]
    [TestCase("cn", "zh-CN")]
    [TestCase("tw", "zh-TW")]
    public void ToLocale_MapsAppCodes(string code, string locale)
    {
        SpeechLanguages.ToLocale(code).Should().Be(locale);
    }

    [TestCase(null, "cn", "cn")]
    [TestCase("auto", "cn", "cn")]
    [TestCase("ja", "tw", "tw")]
    [TestCase("en", "cn", "en")]
    [TestCase("zh-TW", "en", "tw")]
    [TestCase(null, null, "en")]
    [TestCase(null, "bogus", "en")]
    public void Resolve_PrefersRequestThenConfiguredDefaultThenEnglish(string? requested, string? configuredDefault, string expected)
    {
        SpeechLanguages.Resolve(requested, configuredDefault).Should().Be(expected);
    }
}
