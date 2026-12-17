using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class PasswordResetTests : TestBase
{
    private Mock<IUserService> _userServiceMock = null!;
    private Mock<IEmailSender> _emailSenderMock = null!;
    private Mock<IRefreshTokenService> _refreshTokenServiceMock = null!;
    private PasswordService _service = null!;
    private User _user = null!;
    private string? _sentBody;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _user = DataBuilder.CreateUser(u => u.Email = "reset@example.com");

        _userServiceMock = TestMockFactory.CreateUserServiceMock();
        _userServiceMock.Setup(x => x.GetUserByEmailAsync(_user.Email)).ReturnsAsync(_user);
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);

        _emailSenderMock = new Mock<IEmailSender>();
        _emailSenderMock
            .Setup(x => x.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback<string, string, string>((_, _, body) => _sentBody = body)
            .Returns(Task.CompletedTask);

        _refreshTokenServiceMock = new Mock<IRefreshTokenService>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["FRONTEND_URL"] = "https://app.example.com" })
            .Build();

        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);

        _service = new PasswordService(
            _userServiceMock.Object, cache, _emailSenderMock.Object, _refreshTokenServiceMock.Object, configuration);
    }

    private string ExtractToken() =>
        Uri.UnescapeDataString(_sentBody!.Split("token=")[1].Split('"')[0]);

    [Test]
    public async Task ForgotPasswordAsync_KnownUser_EmailsResetLinkToFrontend()
    {
        await _service.ForgotPasswordAsync(_user.Email);

        _emailSenderMock.Verify(x => x.SendAsync(_user.Email, It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        _sentBody.Should().Contain("https://app.example.com/reset-password?token=");
    }

    [Test]
    public async Task ForgotPasswordAsync_UnknownUser_ReturnsTrueWithoutSending()
    {
        _userServiceMock.Setup(x => x.GetUserByEmailAsync("nobody@example.com")).ReturnsAsync((User?)null);

        var result = await _service.ForgotPasswordAsync("nobody@example.com");

        result.Should().BeTrue();
        _emailSenderMock.Verify(x => x.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public async Task ResetPasswordAsync_ValidToken_ChangesPasswordRevokesSessionsAndTokenIsSingleUse()
    {
        await _service.ForgotPasswordAsync(_user.Email);
        var token = ExtractToken();

        (await _service.ResetPasswordAsync(token, "BrandNewPass123!")).Should().BeTrue();

        _service.VerifyPasswordHash("BrandNewPass123!", _user.PasswordHash).Should().BeTrue();
        _refreshTokenServiceMock.Verify(x => x.RevokeAllForUserAsync(_user.Id), Times.Once);
        (await _service.ResetPasswordAsync(token, "AnotherPass123!")).Should().BeFalse();
    }

    [Test]
    public async Task ResetPasswordAsync_UnknownToken_ReturnsFalse()
    {
        (await _service.ResetPasswordAsync("made-up-token", "BrandNewPass123!")).Should().BeFalse();
    }

    [Test]
    public async Task ResetPasswordAsync_UnverifiedAccount_UnlinksProviderAndMarksEmailVerified()
    {
        // Someone signed up first with this address through an unverified provider identity; the mailbox owner
        // proves ownership via the emailed link, so that identity must stop opening the account.
        _user.IsEmailVerified = false;
        await _service.ForgotPasswordAsync(_user.Email);

        (await _service.ResetPasswordAsync(ExtractToken(), "BrandNewPass123!")).Should().BeTrue();

        _userServiceMock.Verify(x => x.UnlinkAllExternalLoginsAsync(_user.Id), Times.Once);
        _user.IsEmailVerified.Should().BeTrue();
    }

    [Test]
    public async Task ResetPasswordAsync_VerifiedAccount_KeepsLinkedProvider()
    {
        _user.IsEmailVerified = true;
        await _service.ForgotPasswordAsync(_user.Email);

        (await _service.ResetPasswordAsync(ExtractToken(), "BrandNewPass123!")).Should().BeTrue();

        _userServiceMock.Verify(x => x.UnlinkAllExternalLoginsAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task ForgotPasswordAsync_IssuedTwice_InvalidatesPriorToken()
    {
        await _service.ForgotPasswordAsync(_user.Email);
        var firstToken = ExtractToken();

        await _service.ForgotPasswordAsync(_user.Email);
        var secondToken = ExtractToken();

        (await _service.ResetPasswordAsync(firstToken, "BrandNewPass123!")).Should().BeFalse();
        (await _service.ResetPasswordAsync(secondToken, "BrandNewPass123!")).Should().BeTrue();
        _userServiceMock.Verify(x => x.ExecuteInTransactionAsync(It.IsAny<Func<Task<bool>>>()), Times.Once);
    }

    [TestCase("")]
    [TestCase(null)]
    public void VerifyPasswordHash_EmptyStoredHash_ReturnsFalse(string? storedHash)
    {
        _service.VerifyPasswordHash("BrandNewPass123!", storedHash!).Should().BeFalse();
    }

    [Test]
    public async Task ResetPasswordAsync_InvalidPasswordDoesNotExtendTokenTtl()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var cache = new MemoryCacheService(new MemoryCache(new MemoryCacheOptions()), NullLogger<MemoryCacheService>.Instance);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["FRONTEND_URL"] = "https://app.example.com" })
            .Build();
        var service = new PasswordService(
            _userServiceMock.Object, cache, _emailSenderMock.Object, _refreshTokenServiceMock.Object, config, fakeTime);

        await service.ForgotPasswordAsync(_user.Email);
        var token = ExtractToken();

        fakeTime.Advance(TimeSpan.FromMinutes(25));
        var act = () => service.ResetPasswordAsync(token, "weak");
        await act.Should().ThrowAsync<ArgumentException>();

        // 6 more minutes (31 total): original 30-min TTL must have expired despite the failed attempt at 25m
        fakeTime.Advance(TimeSpan.FromMinutes(6));
        (await service.ResetPasswordAsync(token, "BrandNewPass123!")).Should().BeFalse();
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;
        public FakeTimeProvider(DateTimeOffset start) => _utcNow = start;
        public override DateTimeOffset GetUtcNow() => _utcNow;
        public void Advance(TimeSpan delta) => _utcNow = _utcNow.Add(delta);
    }
}
