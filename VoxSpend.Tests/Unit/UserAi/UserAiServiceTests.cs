using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services.UserAi;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.UserAi;

/// <summary>
/// Scenario: a user may save their own AI key. Their requests then use it; without one they use the
/// server's key, unless the server requires users to bring their own.
/// </summary>
[TestFixture]
public class UserAiServiceTests : TestBase
{
    private static readonly string EncryptionKey = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());
    private readonly Guid _alice = Guid.NewGuid();
    private readonly Guid _bob = Guid.NewGuid();

    private Mock<IAiServiceProvider> _provider = null!;
    private Mock<IAiService> _serverAi = null!;
    private Mock<IAiService> _userAi = null!;
    private VoxSpend.Data.AppDbContext _db = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _serverAi = new Mock<IAiService>();
        _userAi = new Mock<IAiService>();
        _userAi.SetupGet(a => a.Model).Returns("gpt-4.1-mini");
        _userAi.Setup(a => a.ProcessAsync<It.IsAnyType>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(new InvocationFunc(inv =>
            {
                var type = inv.Method.GetGenericArguments()[0];
                var reply = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(type);
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(type).Invoke(null, new[] { reply })!;
            }));

        _provider = new Mock<IAiServiceProvider>();
        _provider.SetupGet(p => p.DefaultProvider).Returns("openrouter");
        _provider.Setup(p => p.GetAvailableProviders()).Returns(new[] { new AiProviderInfo("openrouter", "m") });
        _provider.Setup(p => p.Get(It.IsAny<string?>(), It.IsAny<string?>())).Returns(_serverAi.Object);
        _provider.Setup(p => p.GetWithKey(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>())).Returns(_userAi.Object);
        _provider.Setup(p => p.DefaultModelFor(It.IsAny<string>())).Returns("default-model");
    }

    [TearDown]
    public override void TearDown() => _db.Dispose();

    private UserAiService Create(bool allowServerKey = true, string? encryptionKey = null, int dailyLimit = 0, TimeProvider? time = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [UserAiService.AllowServerKeyConfigKey] = allowServerKey.ToString(),
            [AesGcmApiKeyProtector.ConfigKey] = encryptionKey ?? EncryptionKey,
            [UserAiService.DailyLimitConfigKey] = dailyLimit.ToString(),
        }).Build();
        return new UserAiService(_provider.Object, new UserAiCredentialRepository(_db), new AesGcmApiKeyProtector(config), config,
            new AiDailyUsageRepository(_db), time);
    }

    [Test]
    public async Task NoUserKey_UsesTheServerKey()
    {
        var ai = await Create().GetAsync(_alice);

        ai.Should().BeSameAs(_serverAi.Object);
    }

    [Test]
    public async Task NoUserKey_ServerHasNoKey_AsksForOwnKeyWithoutNamingConfiguration()
    {
        _provider.Setup(p => p.GetAvailableProviders()).Returns(Array.Empty<AiProviderInfo>());

        var act = () => Create().GetAsync(_alice);

        (await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("*Settings → AI*"))
            .Which.Message.Should().NotContain("AiSettings");
        _provider.Verify(p => p.Get(It.IsAny<string?>(), It.IsAny<string?>()), Times.Never);
    }

    [Test]
    public async Task NoUserKey_ServerHasNoKey_UserKeysOff_SaysToAddManually()
    {
        _provider.Setup(p => p.GetAvailableProviders()).Returns(Array.Empty<AiProviderInfo>());

        var act = () => Create(encryptionKey: "").GetAsync(_alice);

        await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("*add transactions manually*");
    }

    [Test]
    public async Task NoUserKey_ServerHasNoKey_UnknownProviderRequested_KeepsTheProviderError()
    {
        _provider.Setup(p => p.GetAvailableProviders()).Returns(Array.Empty<AiProviderInfo>());
        _provider.Setup(p => p.Get("nope", null)).Throws(new AiProviderUnavailableException("Unknown AI provider 'nope'."));

        var act = () => Create().GetAsync(_alice, new AiSelection("nope", null));

        await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("Unknown AI provider*");
    }

    [Test]
    public async Task NoUserKey_ServerKeyNotAllowed_AsksForOwnKey()
    {
        var act = () => Create(allowServerKey: false).GetAsync(_alice);

        await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("*own AI API key*");
    }

    [Test]
    public async Task SavedKey_IsUsedWithItsModel_AndNeverStoredOrReturnedInPlainText()
    {
        var service = Create(allowServerKey: false);

        var dto = await service.SaveKeyAsync(_alice, "OpenAI", new SaveUserAiKeyDto("sk-alice-0000-1234", "gpt-4.1-mini"));
        var ai = await service.GetAsync(_alice);

        ai.Should().BeSameAs(_userAi.Object);
        _provider.Verify(p => p.GetWithKey("openai", "sk-alice-0000-1234", "gpt-4.1-mini"));
        dto.KeyHint.Should().Be("1234");
        dto.IsDefault.Should().BeTrue();
        var row = _db.UserAiCredentials.Single();
        row.EncryptedApiKey.Should().NotContain("sk-alice");
        row.Provider.Should().Be("openai");
    }

    [Test]
    public async Task AnotherUsersKey_IsNotUsed()
    {
        var service = Create();
        await service.SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-alice-0000-1234", null));

        (await service.GetAsync(_bob)).Should().BeSameAs(_serverAi.Object);
    }

    [Test]
    public async Task RequestedProviderWithoutUserKey_FallsBackToServer()
    {
        _provider.Setup(p => p.GetAvailableProviders())
            .Returns(new[] { new AiProviderInfo("openrouter", "m"), new AiProviderInfo("anthropic", "m") });
        var service = Create();
        await service.SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-alice-0000-1234", null));

        var ai = await service.GetAsync(_alice, new AiSelection("anthropic"));

        ai.Should().BeSameAs(_serverAi.Object);
        _provider.Verify(p => p.Get("anthropic", null));
    }

    [Test]
    public async Task KeyThatFailsTheCheck_IsNotSaved()
    {
        _userAi.Setup(a => a.ProcessAsync<It.IsAnyType>(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<float>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(new InvocationFunc(inv =>
            {
                var type = inv.Method.GetGenericArguments()[0];
                return typeof(Task).GetMethod(nameof(Task.FromResult))!.MakeGenericMethod(type).Invoke(null, new object?[] { null })!;
            }));

        var act = () => Create().SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-wrong-key-123", null));

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*Could not use this key*");
        _db.UserAiCredentials.Should().BeEmpty();
    }

    [TestCase("openai", "short")]
    [TestCase("openai", "has spaces in it")]
    [TestCase("openai", "sk-key\nwith-newline")]
    [TestCase("openai", "sk-key\twith-tab")]
    [TestCase("openai", "sk-key-中文-nonascii")]
    [TestCase("whisper", "sk-valid-looking-key")]
    public async Task InvalidInput_IsRejectedWithoutCallingTheProvider(string provider, string key)
    {
        var act = () => Create().SaveKeyAsync(_alice, provider, new SaveUserAiKeyDto(key, null));

        await act.Should().ThrowAsync<ValidationException>();
        _provider.Verify(p => p.GetWithKey(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Test]
    public async Task EncryptionNotConfigured_SavingIsRefused()
    {
        var act = () => Create(encryptionKey: "").SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-alice-0000-1234", null));

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*not enabled*");
    }

    [Test]
    public async Task ServerKeyChanged_SavedKeyAsksToBeEnteredAgain()
    {
        await Create().SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-alice-0000-1234", null));
        var otherServer = Create(encryptionKey: Convert.ToBase64String(new byte[32]));

        var act = () => otherServer.GetAsync(_alice);

        await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("*enter it again*");
    }

    [Test]
    public async Task Default_FollowsTheLastSavedOrChosen_AndMovesWhenDeleted()
    {
        var service = Create();
        await service.SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-openai-1111", null));
        await service.SaveKeyAsync(_alice, "anthropic", new SaveUserAiKeyDto("sk-ant-2222", null, MakeDefault: false));

        (await service.GetSettingsAsync(_alice)).Keys.Single(k => k.IsDefault).Provider.Should().Be("openai");

        (await service.SetDefaultAsync(_alice, "anthropic")).Should().BeTrue();
        (await service.GetSettingsAsync(_alice)).Keys.Single(k => k.IsDefault).Provider.Should().Be("anthropic");

        (await service.DeleteKeyAsync(_alice, "anthropic")).Should().BeTrue();
        var settings = await service.GetSettingsAsync(_alice);
        settings.Keys.Should().ContainSingle().Which.IsDefault.Should().BeTrue();
        settings.Keys[0].EffectiveModel.Should().Be("default-model");
    }

    [Test]
    public async Task Resolve_NoUserKey_IsTheServersDefaultProvider()
    {
        var choice = await Create().ResolveAsync(_alice);

        choice.Should().Be(new UserAiChoice("openrouter", null, null));
        choice.IsUserKey.Should().BeFalse();
    }

    [Test]
    public async Task Resolve_UserKey_ReturnsTheirDecryptedKeyAndModel()
    {
        var service = Create();
        await service.SaveKeyAsync(_alice, "gemini", new SaveUserAiKeyDto("AIza-alice-0000-1234", "gemini-2.5-pro"));

        var choice = await service.ResolveAsync(_alice);

        choice.Should().Be(new UserAiChoice("gemini", "AIza-alice-0000-1234", "gemini-2.5-pro"));
        choice.ToString().Should().NotContain("AIza", "the key must never end up in a log line");
        (await service.ResolveAsync(_bob)).IsUserKey.Should().BeFalse("keys are per user");
    }

    [Test]
    public async Task Resolve_NoUserKey_ServerKeysOff_Throws()
    {
        var act = () => Create(allowServerKey: false).ResolveAsync(_alice);

        await act.Should().ThrowAsync<AiProviderUnavailableException>().WithMessage("*Settings → AI*");
    }

    // Daily limit on the server's key (AiSettings:DailyServerRequestLimit)

    [Test]
    public async Task DailyLimit_ServerKey_AllowsTheLimitThenRefusesWith429Code()
    {
        var service = Create(dailyLimit: 2);

        await service.ReserveAsync(_alice);
        await service.ReserveAsync(_alice);
        var act = () => service.ReserveAsync(_alice);

        (await act.Should().ThrowAsync<AiDailyLimitExceededException>())
            .Which.Message.Should().Contain("2 free AI requests").And.Contain("Settings → AI");
        (await service.GetSettingsAsync(_alice)).Should().BeEquivalentTo(new { DailyLimit = 2, UsedToday = 2 });
    }

    [Test]
    public async Task DailyLimit_IsPerUser()
    {
        var service = Create(dailyLimit: 1);
        await service.ReserveAsync(_alice);

        var act = () => service.ReserveAsync(_bob);

        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task DailyLimit_OwnKey_IsNeverCounted()
    {
        var service = Create(dailyLimit: 1);
        await service.SaveKeyAsync(_alice, "openai", new SaveUserAiKeyDto("sk-alice-0000-1234", null));

        for (var i = 0; i < 3; i++)
            await service.ReserveAsync(_alice);

        (await service.GetSettingsAsync(_alice)).UsedToday.Should().Be(0);
    }

    [Test]
    public async Task DailyLimit_RefundedRequest_IsGivenBack()
    {
        var service = Create(dailyLimit: 1);

        var lease = await service.ReserveAsync(_alice);
        await lease.RefundAsync();
        var act = () => service.ReserveAsync(_alice);

        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task DailyLimit_ResetsOnTheNextUtcDay()
    {
        var clock = new SettableTime(new DateTimeOffset(2026, 12, 20, 23, 59, 0, TimeSpan.Zero));
        var service = Create(dailyLimit: 1, time: clock);
        await service.ReserveAsync(_alice);

        clock.Now = clock.Now.AddMinutes(2);
        var act = () => service.ReserveAsync(_alice);

        await act.Should().NotThrowAsync();
    }

    [Test]
    public async Task DailyLimit_Zero_CountsNothingAndReportsNoLimit()
    {
        var service = Create(dailyLimit: 0);

        for (var i = 0; i < 10; i++)
            await service.ReserveAsync(_alice);

        (await service.GetSettingsAsync(_alice)).Should().BeEquivalentTo(new { DailyLimit = (int?)null, UsedToday = 0 });
    }

    private sealed class SettableTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
