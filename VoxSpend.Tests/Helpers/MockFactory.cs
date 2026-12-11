using Microsoft.Extensions.Configuration;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;
using System.Net.Http;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace VoxSpend.Tests.Helpers;

public static class TestMockFactory
{
    public static Mock<ITransactionRepository> CreateTransactionRepositoryMock()
    {
        var mock = new Mock<ITransactionRepository>();

        // Run the unit of work inline so service logic inside ExecuteInTransactionAsync executes
        mock.Setup(r => r.ExecuteInTransactionAsync(It.IsAny<Func<Task<Transaction>>>()))
            .Returns<Func<Task<Transaction>>>(op => op());
        mock.Setup(r => r.ExecuteInTransactionAsync(It.IsAny<Func<Task<bool>>>()))
            .Returns<Func<Task<bool>>>(op => op());
        mock.Setup(r => r.ExecuteInTransactionAsync(It.IsAny<Func<Task<IEnumerable<Transaction>>>>()))
            .Returns<Func<Task<IEnumerable<Transaction>>>>(op => op());

        return mock;
    }

    public static Mock<ICategoryRepository> CreateCategoryRepositoryMock()
    {
        return new Mock<ICategoryRepository>();
    }


    public static Mock<IUserRepository> CreateUserRepositoryMock()
    {
        return new Mock<IUserRepository>();
    }

    public static Mock<ITransactionService> CreateTransactionServiceMock()
    {
        return new Mock<ITransactionService>();
    }

    public static Mock<ICategoryService> CreateCategoryServiceMock()
    {
        return new Mock<ICategoryService>();
    }

    public static Mock<ITagService> CreateTagServiceMock()
    {
        return new Mock<ITagService>();
    }

    public static Mock<IUserService> CreateUserServiceMock()
    {
        var mock = new Mock<IUserService>();
        mock.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task<bool>>>()))
            .Returns<Func<Task<bool>>>(op => op());
        return mock;
    }

    public static Mock<IAuthService> CreateAuthServiceMock()
    {
        return new Mock<IAuthService>();
    }

    public static Mock<IConfiguration> CreateConfigurationMock(Dictionary<string, string>? configValues = null)
    {
        var mock = new Mock<IConfiguration>();
        
        if (configValues != null)
        {
            foreach (var kvp in configValues)
            {
                mock.Setup(x => x[kvp.Key]).Returns(kvp.Value);
            }
        }

        // Set up default JWT settings
        var defaultConfig = new Dictionary<string, string>
        {
            ["JwtSettings:Issuer"] = "VoxSpend",
            ["JwtSettings:Audience"] = "VoxSpendClient",
            ["JwtSettings:Secret"] = "SuperSecretKeyForTestingPurposesOnly12345678901234567890",
            ["JwtSettings:TokenExpiryMinutes"] = "60",
            ["JwtSettings:RefreshTokenExpiryDays"] = "7"
        };

        foreach (var kvp in defaultConfig)
        {
            if (configValues == null || !configValues.ContainsKey(kvp.Key))
            {
                mock.Setup(x => x[kvp.Key]).Returns(kvp.Value);
            }
        }

        return mock;
    }

    public static Mock<IHttpClientFactory> CreateHttpClientFactoryMock()
    {
        var mock = new Mock<IHttpClientFactory>();
        var httpClient = new HttpClient();
        mock.Setup(x => x.CreateClient(It.IsAny<string>())).Returns(httpClient);
        return mock;
    }

    public static Mock<HttpContext> CreateHttpContextMock(Guid? userId = null, string? email = null)
    {
        var mock = new Mock<HttpContext>();
        var user = new ClaimsPrincipal();

        // Real request/response so controllers can read and write cookies
        var realContext = new DefaultHttpContext();
        mock.Setup(x => x.Request).Returns(realContext.Request);
        mock.Setup(x => x.Response).Returns(realContext.Response);
        
        if (userId.HasValue || !string.IsNullOrEmpty(email))
        {
            var claims = new List<Claim>();
            if (userId.HasValue)
            {
                claims.Add(new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString()));
            }
            if (!string.IsNullOrEmpty(email))
            {
                claims.Add(new Claim(ClaimTypes.Email, email));
            }
            
            var identity = new ClaimsIdentity(claims, "test");
            user = new ClaimsPrincipal(identity);
        }
        
        mock.Setup(x => x.User).Returns(user);
        return mock;
    }

    public static Mock<IHttpContextAccessor> CreateHttpContextAccessorMock(Guid? userId = null, string? email = null)
    {
        var mock = new Mock<IHttpContextAccessor>();
        var httpContext = CreateHttpContextMock(userId, email);
        mock.Setup(x => x.HttpContext).Returns(httpContext.Object);
        return mock;
    }
}