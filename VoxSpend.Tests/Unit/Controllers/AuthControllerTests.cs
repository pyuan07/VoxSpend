using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Security.Claims;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Tests.Helpers;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;
using VoxSpend.WebApi.Models.Requests;
using VoxSpend.WebApi.Models.Responses;

namespace VoxSpend.Tests.Unit.Controllers;

[TestFixture]
public class AuthControllerTests : TestBase
{
    private Mock<IAuthService> _authServiceMock = null!;
    private AuthController _authController = null!;
    private Mock<HttpContext> _httpContextMock = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _authServiceMock = TestMockFactory.CreateAuthServiceMock();
        _authController = new AuthController(_authServiceMock.Object);
        
        // Setup HttpContext
        _httpContextMock = TestMockFactory.CreateHttpContextMock();
        _authController.ControllerContext = new ControllerContext
        {
            HttpContext = _httpContextMock.Object
        };
    }

    [Test]
    public async Task Register_WithValidRequest_ReturnsOkResult()
    {
        // Arrange
        var request = new RegisterUserDto
        {
            Email = "test@example.com",
            Username = "testuser",
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        };

        _authServiceMock.Setup(x => x.RegisterUserAsync(request))
            .ReturnsAsync(true);

        // Act
        var result = await _authController.Register(request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeTrue();
        apiResponse.Message.Should().Be("User Registered Successfully!");
    }

    [Test]
    public async Task Register_WithMismatchedPasswords_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterUserDto
        {
            Email = "test@example.com",
            Username = "testuser",
            Password = "Password123!",
            ConfirmPassword = "DifferentPassword!"
        };

        // Act
        var result = await _authController.Register(request);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var apiResponse = badRequestResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeFalse();
        apiResponse.Message.Should().Be("Passwords do not match");
    }

    [Test]
    public async Task Login_WithValidCredentials_ReturnsOkResult()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        _authServiceMock.Setup(x => x.AuthenticateAsync(request.Email, request.Password))
            .ReturnsAsync(("jwt-token", "refresh-token"));

        // Login writes the refresh-token cookie, so it needs a real Response
        var httpContext = new DefaultHttpContext();
        _authController.ControllerContext = new ControllerContext { HttpContext = httpContext };

        // Act
        var result = await _authController.Login(request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse<AuthResponse>>().Subject;
        
        apiResponse.Success.Should().BeTrue();
        apiResponse.Data.Should().NotBeNull();
        apiResponse.Data!.Token.Should().Be("jwt-token");

        // The refresh token is sent only as an HTTP-only cookie, never in the body
        apiResponse.Data.RefreshToken.Should().BeNull();
        var setCookie = httpContext.Response.Headers.SetCookie.ToString();
        setCookie.Should().Contain("refreshToken=refresh-token");
        setCookie.Should().Contain("httponly");
    }

    [Test]
    public async Task Login_WithInvalidCredentials_ThrowsException()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "test@example.com",
            Password = "wrongpassword"
        };

        _authServiceMock.Setup(x => x.AuthenticateAsync(request.Email, request.Password))
            .ThrowsAsync(new Exception("Invalid email or password"));

        // Act & Assert
        var act = () => _authController.Login(request);
        await act.Should().ThrowAsync<Exception>()
            .WithMessage("Invalid email or password");
    }

    [Test]
    public async Task ChangePassword_WithValidRequest_ReturnsOkResult()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var request = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        // Setup authenticated user
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        var identity = new ClaimsIdentity(claims, "test");
        var principal = new ClaimsPrincipal(identity);
        _httpContextMock.Setup(x => x.User).Returns(principal);

        _authServiceMock.Setup(x => x.ChangePasswordAsync(userId, request.CurrentPassword, request.NewPassword))
            .ReturnsAsync(true);

        // Act
        var result = await _authController.ChangePassword(request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeTrue();
        apiResponse.Message.Should().Be("Password Changed Successfully!");
    }

    [Test]
    public async Task ChangePassword_WithMismatchedPasswords_ReturnsBadRequest()
    {
        // Arrange
        var request = new ChangePasswordRequest
        {
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "DifferentPassword!"
        };

        // Act
        var result = await _authController.ChangePassword(request);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var apiResponse = badRequestResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeFalse();
        apiResponse.Message.Should().Be("Passwords do not match");
    }

    [Test]
    public async Task ResetPassword_WithValidData_ReturnsOkResult()
    {
        // Arrange
        var request = new ResetPasswordRequest
        {
            Token = "valid-reset-token",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        _authServiceMock.Setup(x => x.ResetPasswordAsync(request.Token, request.NewPassword))
            .ReturnsAsync(true);

        // Act
        var result = await _authController.ResetPassword(request);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var apiResponse = okResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeTrue();
        apiResponse.Message.Should().Be("Password Reset Successfully!");
    }

    [Test]
    public async Task ResetPassword_WithInvalidToken_ReturnsBadRequest()
    {
        // Arrange
        var request = new ResetPasswordRequest
        {
            Token = "invalid-reset-token",
            NewPassword = "NewPassword123!",
            ConfirmPassword = "NewPassword123!"
        };

        _authServiceMock.Setup(x => x.ResetPasswordAsync(request.Token, request.NewPassword))
            .ReturnsAsync(false);

        // Act
        var result = await _authController.ResetPassword(request);

        // Assert
        var badRequestResult = result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var apiResponse = badRequestResult.Value.Should().BeOfType<ApiResponse>().Subject;
        
        apiResponse.Success.Should().BeFalse();
        apiResponse.Message.Should().Be("Invalid or expired token");
    }
}