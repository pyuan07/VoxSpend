using FluentAssertions;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Password changes and resets must sign out every existing session.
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
        _passwordService = new PasswordService(_userService.Object, _cacheService.Object, _refreshTokenService.Object);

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

    [Test]
    public async Task ResetPasswordAsync_RevokesAllRefreshTokens()
    {
        const string resetToken = "reset-token";
        string? email = _user.Email;
        _cacheService.Setup(c => c.TryGetValue<string>(resetToken, out email)).Returns(true);

        var result = await _passwordService.ResetPasswordAsync(resetToken, NewPassword);

        result.Should().BeTrue();
        _refreshTokenService.Verify(s => s.RevokeAllForUserAsync(_user.Id), Times.Once);
    }
}
