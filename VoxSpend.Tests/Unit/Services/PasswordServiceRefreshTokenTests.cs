using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Password changes must sign out every existing session (resets are covered in PasswordResetTests).
/// </summary>
[TestFixture]
public class PasswordServiceRefreshTokenTests : TestBase
{
    private const string CurrentPassword = "OldPassword1!";
    private const string NewPassword = "NewPassword2@";

    private Mock<IUserService> _userService = null!;
    private Mock<ICacheService> _cacheService = null!;
    private Mock<IRefreshTokenService> _refreshTokenService = null!;
    private PasswordService _passwordService = null!;
    private User _user = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _userService = new Mock<IUserService>();
        _cacheService = new Mock<ICacheService>();
        _refreshTokenService = new Mock<IRefreshTokenService>();
        _passwordService = new PasswordService(
            _userService.Object,
            _cacheService.Object,
            new Mock<IEmailSender>().Object,
            _refreshTokenService.Object,
            new ConfigurationBuilder().Build());

        _user = DataBuilder.CreateUser(u => u.PasswordHash = _passwordService.CreatePasswordHash(CurrentPassword));
        _userService.Setup(s => s.GetUserByIdAsync(_user.Id)).ReturnsAsync(_user);
        _userService.Setup(s => s.GetUserByEmailAsync(_user.Email)).ReturnsAsync(_user);
        _userService.Setup(s => s.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);
    }

    [Test]
    public async Task ChangePasswordAsync_RevokesAllRefreshTokens()
    {
        var result = await _passwordService.ChangePasswordAsync(_user.Id, CurrentPassword, NewPassword);

        result.Should().BeTrue();
        _refreshTokenService.Verify(s => s.RevokeAllForUserAsync(_user.Id), Times.Once);
    }

    [Test]
    public async Task ChangePasswordAsync_WithWrongCurrentPassword_DoesNotRevoke()
    {
        var act = () => _passwordService.ChangePasswordAsync(_user.Id, "WrongPassword9#", NewPassword);

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
        _refreshTokenService.Verify(s => s.RevokeAllForUserAsync(It.IsAny<Guid>()), Times.Never);
    }
}
