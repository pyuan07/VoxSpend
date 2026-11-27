using FluentAssertions;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: during onboarding the user picks a voice language and finishes (or skips) the steps.
/// </summary>
[TestFixture]
public class UserServiceOnboardingTests : TestBase
{
    private AppDbContext _db = null!;
    private User _user = null!;
    private UserService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _user = DataBuilder.CreateUser(u => u.OnboardingCompletedAt = null);
        _db.Users.Add(_user);
        _db.SaveChanges();
        _service = new UserService(
            new Repository<User>(_db),
            new ConfigurationBuilder().Build(),
            new Repository<Account>(_db),
            new Repository<UserExternalLogin>(_db));
    }

    [TearDown]
    public override void TearDown() => _db.Dispose();

    private User Reload() => _db.Users.Single(u => u.Id == _user.Id);

    [TestCase("zh-TW", "tw")]
    [TestCase("cn", "cn")]
    [TestCase("auto", null)]
    public async Task UpdateProfile_StoresTheNormalizedVoiceLanguage(string input, string? expected)
    {
        _user.VoiceLanguage = "en";

        await _service.UpdateUserProfileAsync(_user.Id, CurrencyCode.MYR, "en", input);

        Reload().VoiceLanguage.Should().Be(expected);
        Reload().DefaultCurrency.Should().Be(CurrencyCode.MYR);
    }

    [Test]
    public async Task UpdateProfile_WithoutVoiceLanguage_KeepsIt()
    {
        _user.VoiceLanguage = "tw";

        await _service.UpdateUserProfileAsync(_user.Id, CurrencyCode.USD, "en");

        Reload().VoiceLanguage.Should().Be("tw");
    }

    [Test]
    public async Task UpdateProfile_UnsupportedVoiceLanguage_Throws()
    {
        var act = () => _service.UpdateUserProfileAsync(_user.Id, CurrencyCode.USD, "en", "klingon");

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Test]
    public async Task CompleteOnboarding_SetsTheTimeOnce()
    {
        Reload().OnboardingCompletedAt.Should().BeNull();

        await _service.CompleteOnboardingAsync(_user.Id);
        var first = Reload().OnboardingCompletedAt;
        await _service.CompleteOnboardingAsync(_user.Id);

        first.Should().NotBeNull();
        Reload().OnboardingCompletedAt.Should().Be(first);
    }
}
