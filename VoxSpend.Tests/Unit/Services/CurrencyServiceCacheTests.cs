using NUnit.Framework;
using VoxSpend.Core.Services;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Interfaces.Repositories;
using Moq;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace VoxSpend.Tests.Unit.Services
{
    [TestFixture]
    public class CurrencyServiceCacheTests
    {
        private Mock<IRepository<VoxSpend.Data.Entities.ExchangeRate>> _mockRepository;
        private Mock<HttpClient> _mockHttpClient;
        private Mock<IConfiguration> _mockConfiguration;
        private Mock<ILogger<CurrencyRateService>> _mockLogger;
        private CurrencyRateService _service;

        [SetUp]
        public void Setup()
        {
            _mockRepository = new Mock<IRepository<VoxSpend.Data.Entities.ExchangeRate>>();
            _mockHttpClient = new Mock<HttpClient>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockLogger = new Mock<ILogger<CurrencyRateService>>();
            
            // Setup configuration
            _mockConfiguration.Setup(c => c["ExternalServices:FixerIO:ApiKey"]).Returns("test-api-key");
            
            _service = new CurrencyRateService(
                _mockRepository.Object,
                _mockHttpClient.Object,
                _mockConfiguration.Object,
                _mockLogger.Object);
        }

        [Test]
        public async Task GetExchangeRateAsync_SameCurrency_ReturnsOne()
        {
            // Act
            var result = await _service.GetExchangeRateAsync("USD", "USD");

            // Assert
            Assert.That(result, Is.EqualTo(1.0m));
            
            // Verify no repository call was made
            _mockRepository.Verify(r => r.GetAllAsync(), Times.Never);
        }

        [Test]
        public async Task GetExchangeRateAsync_ValidStoredRate_ReturnsStoredRate()
        {
            // Arrange
            var storedRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    FromCurrency = "SGD",
                    ToCurrency = "MYR", 
                    Rate = 3.287m,
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddHours(-1) // Recent rate
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(storedRates);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(3.287m));
            _mockRepository.Verify(r => r.GetAllAsync(), Times.Once);
        }

        [Test]
        public async Task GetExchangeRateAsync_StaleRate_ReturnsStaleRateWithWarning()
        {
            // Arrange
            var staleRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    FromCurrency = "SGD",
                    ToCurrency = "MYR",
                    Rate = 3.287m,
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddDays(-3) // Stale rate
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(staleRates);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(3.287m));
            
            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("stale exchange rate")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task GetExchangeRateAsync_ReverseRateAvailable_ReturnsCalculatedRate()
        {
            // Arrange
            var reverseRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    FromCurrency = "MYR",
                    ToCurrency = "SGD",
                    Rate = 0.304m, // Reverse rate (1/3.287)
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(reverseRates);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(1 / 0.304m).Within(0.001m)); // Should return calculated rate
        }

        [Test]
        public async Task GetExchangeRateAsync_NoRateAvailable_ReturnsNull()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<VoxSpend.Data.Entities.ExchangeRate>());

            // Act
            var result = await _service.GetExchangeRateAsync("XXX", "YYY");

            // Assert
            Assert.That(result, Is.Null);
            
            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("No exchange rate found")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task ConvertCurrencyAsync_ValidRate_ReturnsConvertedAmount()
        {
            // Arrange
            var storedRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    FromCurrency = "SGD",
                    ToCurrency = "MYR",
                    Rate = 3.287m,
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(storedRates);

            // Act
            var result = await _service.ConvertCurrencyAsync(100m, "SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(328.7m)); // 100 * 3.287, rounded to 2 decimal places
        }

        [Test]
        public async Task ConvertCurrencyAsync_SameCurrency_ReturnsOriginalAmount()
        {
            // Act
            var result = await _service.ConvertCurrencyAsync(100m, "USD", "USD");

            // Assert
            Assert.That(result, Is.EqualTo(100m));
        }

        [Test]
        public async Task ConvertCurrencyAsync_NoRateAvailable_ReturnsOriginalAmount()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<VoxSpend.Data.Entities.ExchangeRate>());

            // Act
            var result = await _service.ConvertCurrencyAsync(100m, "XXX", "YYY");

            // Assert
            Assert.That(result, Is.EqualTo(100m)); // Should return original amount when conversion fails
            
            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Cannot convert")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_NoRatesInDatabase_ReturnsTrue()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<VoxSpend.Data.Entities.ExchangeRate>());

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_RecentRates_ReturnsFalse()
        {
            // Arrange
            var recentRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddHours(-1) // Recent
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(recentRates);

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_OldRates_ReturnsTrue()
        {
            // Arrange
            var oldRates = new List<VoxSpend.Data.Entities.ExchangeRate>
            {
                new()
                {
                    IsActive = true,
                    FetchedAt = DateTimeOffset.UtcNow.AddDays(-1) // Old
                }
            };

            _mockRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(oldRates);

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.True);
        }
    }
}