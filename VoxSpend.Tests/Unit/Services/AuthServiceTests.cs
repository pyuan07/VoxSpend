using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using System.Net.Http;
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
    private Mock<IConfiguration> _configurationMock = null!;
    private Mock<IHttpClientFactory> _httpClientFactoryMock = null!;
    private AuthService _authService = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _userServiceMock = TestMockFactory.CreateUserServiceMock();
        _configurationMock = TestMockFactory.CreateConfigurationMock();
        _httpClientFactoryMock = TestMockFactory.CreateHttpClientFactoryMock();
        
        _authService = new AuthService(_userServiceMock.Object, _configurationMock.Object, _httpClientFactoryMock.Object);
    }

    [Test]
    public async Task AuthenticateAsync_WithValidCredentials_ReturnsTokens()
    {
        // Arrange
        var email = "test@example.com";
        var password = "Password123!";
        
        // Create a proper password hash for the test password
        var passwordHash = CreatePasswordHash(password);
        
        var user = DataBuilder.CreateUser(u => 
        {
            u.Email = email;
            u.IsEmailVerified = true;
            u.PasswordHash = passwordHash;
        });

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(email))
            .ReturnsAsync(user);
        
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>()))
            .ReturnsAsync(true);

        // Act
        var result = await _authService.AuthenticateAsync(email, password);

        // Assert
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
    }

    private string CreatePasswordHash(string password)
    {
        using var hmac = new System.Security.Cryptography.HMACSHA512();
        string salt = Convert.ToBase64String(hmac.Key);
        string hash = Convert.ToBase64String(hmac.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password)));
        return $"{salt}:{hash}";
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
        await act.Should().ThrowAsync<Exception>()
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

        _userServiceMock.Setup(x => x.GetUserByEmailAsync(registerDto.Email))
            .ReturnsAsync((User?)null);

        _userServiceMock.Setup(x => x.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CurrencyCode?>()))
            .ReturnsAsync(DataBuilder.CreateUser());

        // Act
        var result = await _authService.RegisterUserAsync(registerDto);

        // Assert
        result.Should().BeTrue();
    }

    [Test]
    public async Task ChangePasswordAsync_WithValidData_ReturnsTrue()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var oldPassword = "OldPassword123!";
        var newPassword = "NewPassword123!";
        
        // Create a proper password hash for the old password
        var oldPasswordHash = CreatePasswordHash(oldPassword);
        
        var user = DataBuilder.CreateUser(u => 
        {
            u.Id = userId;
            u.PasswordHash = oldPasswordHash;
        });

        _userServiceMock.Setup(x => x.GetUserByIdAsync(userId))
            .ReturnsAsync(user);
        
        _userServiceMock.Setup(x => x.UpdateUser(It.IsAny<User>()))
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

        // Act & Assert
        var act = () => _authService.RefreshTokenAsync(refreshToken);
        await act.Should().ThrowAsync<Exception>();
    }

    [Test]
    public void GetUserIdFromToken_WithInvalidToken_ReturnsNull()
    {
        // Arrange
        var invalidToken = "invalid.jwt.token";

        // Act
        var result = _authService.GetUserIdFromToken(invalidToken);

        // Assert
        result.Should().BeNull();
    }
}