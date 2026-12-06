using FluentAssertions;
using VoxSpend.Core.Services.Voices;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class VoskVoiceServiceTests
{
    [TestCase("small", "en", "small")]
    [TestCase("SMALL", "en", "small")]
    [TestCase("en", "cn", "en")]
    [TestCase(null, "cn", "cn")]
    [TestCase("tw", "en", "cn")]
    [TestCase(null, "tw", "cn")]
    public void ResolveModelLanguage_PicksTheModelFolder(string? requested, string defaultLanguage, string expected)
    {
        VoskVoiceService.ResolveModelLanguage(requested, defaultLanguage).Should().Be(expected);
    }
}
