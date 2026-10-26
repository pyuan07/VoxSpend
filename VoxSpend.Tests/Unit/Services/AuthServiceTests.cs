using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class AuthServiceTests : TestBase
{
    private Mock<IUserService> _userServiceMock = null!;
    private Mock<IRefreshTokenService> _refreshTokenServiceMock = null!;
    private PasswordService _passwordService = null!;
    private AuthService _authService = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _userServiceMock = TestMockFactory.CreateUserServiceMock();
        _refreshTokenServiceMock = new Mock<IRefreshTokenService>();
        _refreshTokenServiceMock.Setup(x => x.IssueAsync(It.IsAny<Guid>())).ReturnsAsync("issued-refresh-token");

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"] = "unit-test-secret-that-is-at-least-32-bytes-long",
                ["JwtSettings:Issuer"] = "VoxSpend",
                ["JwtSettings:Audience"] = "VoxSpendClient",
                ["JwtSettings:AccessTokenExpirationMinutes"] = "10"
            })
            .Build();

        _passwordService = new PasswordService(
            _userServiceMock.Object,
            new Mock<ICacheService>().Object,
            new Mock<IEmailSender>().Object,
            _refreshTokenServiceMock.Object,
            configuration);

        _authService = new AuthService(
            _userServiceMock.Object,
            new TokenService(configuration),
            _passwordService,
            new Mock<IOAuthServiceFactory>().Object,
            _refreshTokenServiceMock.Object);
    }

    [Test]
    public async Task AuthenticateAsync_WithValidCredentials_ReturnsTokensAndPersistsRefreshToken()
    {
        // Arrange
        var email = "test@example.com";
        var password = "Password123!";

        var user = DataBuilder.CreateUser(u =>
        {
            u.Email = email;
            u.IsEmailVerified = true;
            u.PasswordHash = _passwordService.CreatePasswordHash(password);
        });

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(email)).ReturnsAsync(user);
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);

        // Act
        var result = await _authService.AuthenticateAsync(email, password);

        // Assert
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().Be("issued-refresh-token");
        _refreshTokenServiceMock.Verify(x => x.IssueAsync(user.Id), Times.Once);
    }

    [Test]
    public async Task AuthenticateAsync_WithInvalidEmail_ThrowsException()
    {
        // Arrange
        var email = "nonexistent@example.com";

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(email)).ReturnsAsync((User?)null);

        // Act & Assert
        var act = () => _authService.AuthenticateAsync(email, "Password123!");
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Invalid email or password");
        _refreshTokenServiceMock.Verify(x => x.IssueAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task RegisterUserAsync_WithValidData_ReturnsTrue()
    {
        // Arrange
        var registerDto = new RegisterUserDto
        {
            Email = "newuser@example.com",
            Username = "testuser",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(registerDto.Email)).ReturnsAsync((User?)null);
        _userServiceMock.Setup(x => x.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CurrencyCode?>()))
            .ReturnsAsync(DataBuilder.CreateUser());

        // Act
        var result = await _authService.RegisterUserAsync(registerDto);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task ChangePasswordAsync_WithValidData_ReturnsTrueAndRevokesAllSessions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var oldPassword = "OldPassword123!";

        var user = DataBuilder.CreateUser(u =>
        {
            u.Id = userId;
            u.PasswordHash = _passwordService.CreatePasswordHash(oldPassword);
        });

        _userServiceMock.Setup(x => x.GetUserByIdAsync(userId)).ReturnsAsync(user);
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);

        // Act
        var result = await _authService.ChangePasswordAsync(userId, oldPassword, "NewPassword123!");

        // Assert
        result.Should().BeTrue();
        _refreshTokenServiceMock.Verify(x => x.RevokeAllForUserAsync(userId), Times.Once);
    }

    [Test]
    public async Task RefreshTokenAsync_WithInvalidToken_ThrowsUnauthorized()
    {
        // Arrange
        _refreshTokenServiceMock.Setup(x => x.RotateAsync("invalid-token"))
            .ReturnsAsync(((Guid, string)?)null);

        // Act & Assert
        var act = () => _authService.RefreshTokenAsync("invalid-token");
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public async Task RefreshTokenAsync_WithValidToken_ReturnsNewAccessAndRotatedRefreshToken()
    {
        // Arrange
        var user = DataBuilder.CreateUser();
        _refreshTokenServiceMock.Setup(x => x.RotateAsync("old-token"))
            .ReturnsAsync((user.Id, "rotated-token"));
        _userServiceMock.Setup(x => x.GetUserByIdAsync(user.Id)).ReturnsAsync(user);
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);

        // Act
        var result = await _authService.RefreshTokenAsync("old-token");

        // Assert
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().Be("rotated-token");
    }

    [Test]
    public async Task LogoutAsync_RevokesRefreshToken()
    {
        // Act
        await _authService.LogoutAsync("session-token");

        // Assert
        _refreshTokenServiceMock.Verify(x => x.RevokeAsync("session-token"), Times.Once);
    }

    [Test]
    public void GetUserIdFromToken_WithInvalidToken_ReturnsNull()
    {
        // Act
        var result = _authService.GetUserIdFromToken("invalid.jwt.token");

        // Assert
        result.Should().BeNull();
    }
}
