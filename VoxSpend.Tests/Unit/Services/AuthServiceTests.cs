using FluentAssertions;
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
    private Mock<ITokenService> _tokenServiceMock = null!;
    private Mock<IPasswordService> _passwordServiceMock = null!;
    private Mock<IOAuthServiceFactory> _oauthServiceFactoryMock = null!;
    private Mock<ICacheService> _cacheServiceMock = null!;
    private AuthService _authService = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _userServiceMock = TestMockFactory.CreateUserServiceMock();
        _tokenServiceMock = new Mock<ITokenService>();
        _passwordServiceMock = new Mock<IPasswordService>();
        _oauthServiceFactoryMock = new Mock<IOAuthServiceFactory>();
        _cacheServiceMock = new Mock<ICacheService>();

        _authService = new AuthService(
            _userServiceMock.Object,
            _tokenServiceMock.Object,
            _passwordServiceMock.Object,
            _oauthServiceFactoryMock.Object,
            _cacheServiceMock.Object);
    }

    [Test]
    public async Task AuthenticateAsync_WithValidCredentials_ReturnsTokens()
    {
        // Arrange
        var email = "test@example.com";
        var password = "Password123!";
        var user = DataBuilder.CreateUser(u =>
        {
            u.Email = email;
            u.IsEmailVerified = true;
            u.PasswordHash = "stored-hash";
        });

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(email)).ReturnsAsync(user);
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);
        _passwordServiceMock.Setup(x => x.VerifyPasswordHash(password, "stored-hash")).Returns(true);
        _tokenServiceMock.Setup(x => x.GenerateJwtToken(user)).Returns("access-token");
        _tokenServiceMock.Setup(x => x.GenerateRefreshToken()).Returns("refresh-token");

        // Act
        var result = await _authService.AuthenticateAsync(email, password);

        // Assert
        result.Token.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        _cacheServiceMock.Verify(
            x => x.Set("refresh_refresh-token", user.Id.ToString(), It.IsAny<TimeSpan>()),
            Times.Once);
    }

    [Test]
    public async Task AuthenticateAsync_WithInvalidEmail_ThrowsException()
    {
        // Arrange
        var email = "nonexistent@example.com";
        var password = "Password123!";

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(email))
            .ReturnsAsync((User?)null);

        // Act & Assert
        var act = () => _authService.AuthenticateAsync(email, password);
        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("Invalid email or password");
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

        _passwordServiceMock.Setup(x => x.ValidatePassword(registerDto.Password))
            .Returns(new PasswordValidationResult { IsValid = true });
        _passwordServiceMock.Setup(x => x.CreatePasswordHash(registerDto.Password))
            .Returns("new-hash");
        _userServiceMock.Setup(x => x.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CurrencyCode?>()))
            .ReturnsAsync(DataBuilder.CreateUser());

        // Act
        var result = await _authService.RegisterUserAsync(registerDto);

        // Assert
        result.Should().BeTrue();
        _userServiceMock.Verify(
            x => x.CreateUserAsync(registerDto.Email, registerDto.Username, "new-hash", It.IsAny<CurrencyCode?>()),
            Times.Once);
    }

    [Test]
    public async Task ChangePasswordAsync_WithValidData_ReturnsTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var oldPassword = "OldPassword123!";
        var newPassword = "NewPassword123!";

        _passwordServiceMock.Setup(x => x.ChangePasswordAsync(userId, oldPassword, newPassword))
            .ReturnsAsync(true);

        // Act
        var result = await _authService.ChangePasswordAsync(userId, oldPassword, newPassword);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task RefreshTokenAsync_WithInvalidToken_ThrowsException()
    {
        // Arrange
        var refreshToken = "invalid-token";
        string? cachedUserId = null;
        _cacheServiceMock.Setup(x => x.TryGetValue($"refresh_{refreshToken}", out cachedUserId))
            .Returns(false);

        // Act & Assert
        var act = () => _authService.RefreshTokenAsync(refreshToken);
        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Test]
    public void GetUserIdFromToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";
        _tokenServiceMock.Setup(x => x.GetUserIdFromToken(invalidToken)).Returns((string?)null);

        // Act
        var result = _authService.GetUserIdFromToken(invalidToken);

        // Assert
        result.Should().BeNull();
    }
}
