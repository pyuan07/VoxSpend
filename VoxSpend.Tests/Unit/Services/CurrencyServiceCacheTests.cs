using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Tests.Unit.Services
{
    [TestFixture]
    public class CurrencyServiceCacheTests
    {
        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;

            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
                Task.FromResult(_respond(request));
        }

        private Mock<IExchangeRateRepository> _mockRepository;
        private Mock<HttpClient> _mockHttpClient;
        private Mock<IConfiguration> _mockConfiguration;
        private Mock<ILogger<CurrencyRateService>> _mockLogger;
        private CurrencyRateService _service;

        [SetUp]
        public void Setup()
        {
            _mockRepository = new Mock<IExchangeRateRepository>();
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
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GetExchangeRateAsync_ValidStoredRate_ReturnsStoredRate()
        {
            // Arrange
            var storedRate = new ExchangeRate
            {
                FromCurrency = "SGD",
                ToCurrency = "MYR",
                Rate = 3.287m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddHours(-1) // Recent rate
            };

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync(storedRate);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(3.287m));
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("SGD", "MYR"), Times.Once);
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("MYR", "SGD"), Times.Never);
        }

        [Test]
        public async Task GetExchangeRateAsync_StaleRate_ReturnsStaleRateWithWarningWithoutDuplicateQuery()
        {
            // Arrange
            var staleRate = new ExchangeRate
            {
                FromCurrency = "SGD",
                ToCurrency = "MYR",
                Rate = 3.287m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddDays(-3) // Stale rate
            };

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync(staleRate);
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("MYR", "SGD")).ReturnsAsync((ExchangeRate?)null);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(3.287m));
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("SGD", "MYR"), Times.Once);
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("MYR", "SGD"), Times.Once);

            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains("stale exchange rate")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task GetExchangeRateAsync_ReverseRateAvailable_ReturnsCalculatedRate()
        {
            // Arrange
            var reverseRate = new ExchangeRate
            {
                FromCurrency = "MYR",
                ToCurrency = "SGD",
                Rate = 0.304m, // Reverse rate (1/3.287)
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
            };

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync((ExchangeRate?)null);
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("MYR", "SGD")).ReturnsAsync(reverseRate);

            // Act
            var result = await _service.GetExchangeRateAsync("SGD", "MYR");

            // Assert
            Assert.That(result, Is.EqualTo(1 / 0.304m).Within(0.001m)); // Should return calculated rate
        }

        [Test]
        public async Task GetExchangeRateAsync_NoRateAvailable_ReturnsNull()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync((ExchangeRate?)null);

            // Act
            var result = await _service.GetExchangeRateAsync("XXX", "YYY");

            // Assert
            Assert.That(result, Is.Null);

            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains("No exchange rate found")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task GetExchangeRateAsync_CachesValidAndMissingRates_AndAvoidsDuplicateRepoCalls()
        {
            using var memoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
            var cache = new MemoryCacheService(memoryCache, NullLogger<MemoryCacheService>.Instance);
            var service = new CurrencyRateService(
                _mockRepository.Object,
                _mockHttpClient.Object,
                _mockConfiguration.Object,
                _mockLogger.Object,
                cacheService: cache);

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync(new ExchangeRate
            {
                FromCurrency = "SGD",
                ToCurrency = "MYR",
                Rate = 3.287m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
            });
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("XXX", "YYY")).ReturnsAsync((ExchangeRate?)null);
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("YYY", "XXX")).ReturnsAsync((ExchangeRate?)null);

            // First call populates cache; second call (case-insensitive) reads from cache
            Assert.That(await service.GetExchangeRateAsync("SGD", "MYR"), Is.EqualTo(3.287m));
            Assert.That(await service.GetExchangeRateAsync("sgd", "myr"), Is.EqualTo(3.287m));
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("SGD", "MYR"), Times.Once);

            // Missing rates are also cached briefly to avoid repeated DB queries
            Assert.That(await service.GetExchangeRateAsync("XXX", "YYY"), Is.Null);
            Assert.That(await service.GetExchangeRateAsync("XXX", "YYY"), Is.Null);
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("XXX", "YYY"), Times.Once);
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("YYY", "XXX"), Times.Once);
        }

        [Test]
        public async Task UpdateExchangeRatesAsync_ReplacesActiveRatesInBatch_SkipsNonPositiveRates_AndInvalidatesCache()
        {
            using var memoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
            var cache = new MemoryCacheService(memoryCache, NullLogger<MemoryCacheService>.Instance);
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ExternalServices:FixerIO:ApiKey"] = "test-api-key",
                    ["ExchangeRates:SupportedCurrencies:0"] = "USD",
                    ["ExchangeRates:SupportedCurrencies:1"] = "MYR"
                })
                .Build();

            using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"success":true,"rates":{"usd":1.1,"myr":4.8,"bad":0,"neg":-2}}""")
            });
            using var httpClient = new HttpClient(handler);

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("USD", "MYR")).ReturnsAsync(new ExchangeRate
            {
                FromCurrency = "USD",
                ToCurrency = "MYR",
                Rate = 4.2m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
            });

            IReadOnlyCollection<ExchangeRate>? capturedBatch = null;
            _mockRepository
                .Setup(r => r.ReplaceActiveRatesAsync(It.IsAny<IReadOnlyCollection<ExchangeRate>>(), It.IsAny<DateTimeOffset>()))
                .Callback<IReadOnlyCollection<ExchangeRate>, DateTimeOffset>((rates, _) => capturedBatch = rates)
                .Returns(Task.CompletedTask);

            var service = new CurrencyRateService(
                _mockRepository.Object,
                httpClient,
                config,
                _mockLogger.Object,
                cacheService: cache);

            // Warm cache first
            Assert.That(await service.GetExchangeRateAsync("USD", "MYR"), Is.EqualTo(4.2m));

            // Update rates from Fixer payload
            var updated = await service.UpdateExchangeRatesAsync();

            Assert.That(updated, Is.True);
            _mockRepository.Verify(r => r.ReplaceActiveRatesAsync(It.IsAny<IReadOnlyCollection<ExchangeRate>>(), It.IsAny<DateTimeOffset>()), Times.Once);
            Assert.That(capturedBatch, Is.Not.Null);
            // 2 direct + 2 reverse + 2 cross rates = 6; BAD and NEG are ignored
            Assert.That(capturedBatch!, Has.Count.EqualTo(6));
            Assert.That(capturedBatch!.Any(r => r.FromCurrency is "BAD" or "NEG" || r.ToCurrency is "BAD" or "NEG"), Is.False);
            Assert.That(capturedBatch!.All(r => r.IsActive), Is.True);

            // Cache must be invalidated so next read queries the repository again
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("USD", "MYR")).ReturnsAsync(new ExchangeRate
            {
                FromCurrency = "USD",
                ToCurrency = "MYR",
                Rate = 4.36m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow
            });
            Assert.That(await service.GetExchangeRateAsync("USD", "MYR"), Is.EqualTo(4.36m));
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("USD", "MYR"), Times.Exactly(2));
        }

        [Test]
        public async Task GetExchangeRateAsync_StaleReverseRate_ReturnsCalculatedRateAndCachesIt()
        {
            using var memoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
            var cache = new MemoryCacheService(memoryCache, NullLogger<MemoryCacheService>.Instance);
            var service = new CurrencyRateService(
                _mockRepository.Object,
                _mockHttpClient.Object,
                _mockConfiguration.Object,
                _mockLogger.Object,
                cacheService: cache);

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync((ExchangeRate?)null);
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("MYR", "SGD")).ReturnsAsync(new ExchangeRate
            {
                FromCurrency = "MYR",
                ToCurrency = "SGD",
                Rate = 0.25m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddDays(-5)
            });

            var first = await service.GetExchangeRateAsync("SGD", "MYR");
            var second = await service.GetExchangeRateAsync("SGD", "MYR");

            Assert.That(first, Is.EqualTo(4.0m));
            Assert.That(second, Is.EqualTo(4.0m));
            _mockRepository.Verify(r => r.GetLatestActiveRateAsync("MYR", "SGD"), Times.Once);
        }

        [Test]
        public async Task GetExchangeRateAsync_MalformedCurrencyCodes_DoNotPolluteCache()
        {
            using var memoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
            var cache = new MemoryCacheService(memoryCache, NullLogger<MemoryCacheService>.Instance);
            var service = new CurrencyRateService(
                _mockRepository.Object,
                _mockHttpClient.Object,
                _mockConfiguration.Object,
                _mockLogger.Object,
                cacheService: cache);

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync((ExchangeRate?)null);

            Assert.That(await service.GetExchangeRateAsync("BAD\nCODE", "USD"), Is.Null);
            Assert.That(memoryCache.Count, Is.EqualTo(0));
        }

        [Test]
        public async Task UpdateExchangeRatesAsync_HttpFailureOrNoPositiveRates_ReturnsFalseWithoutReplacingRates()
        {
            using var failedHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            using var failedClient = new HttpClient(failedHandler);
            var failedService = new CurrencyRateService(
                _mockRepository.Object,
                failedClient,
                _mockConfiguration.Object,
                _mockLogger.Object);

            Assert.That(await failedService.UpdateExchangeRatesAsync(), Is.False);

            using var zeroRatesHandler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"success":true,"rates":{"USD":0,"MYR":-1}}""")
            });
            using var zeroRatesClient = new HttpClient(zeroRatesHandler);
            var zeroRatesService = new CurrencyRateService(
                _mockRepository.Object,
                zeroRatesClient,
                _mockConfiguration.Object,
                _mockLogger.Object);

            Assert.That(await zeroRatesService.UpdateExchangeRatesAsync(), Is.False);
            _mockRepository.Verify(
                r => r.ReplaceActiveRatesAsync(It.IsAny<IReadOnlyCollection<ExchangeRate>>(), It.IsAny<DateTimeOffset>()),
                Times.Never);
        }

        [Test]
        public async Task ConvertCurrencyAsync_ValidRate_ReturnsConvertedAmount()
        {
            // Arrange
            var storedRate = new ExchangeRate
            {
                FromCurrency = "SGD",
                ToCurrency = "MYR",
                Rate = 3.287m,
                IsActive = true,
                FetchedAt = DateTimeOffset.UtcNow.AddHours(-1)
            };

            _mockRepository.Setup(r => r.GetLatestActiveRateAsync("SGD", "MYR")).ReturnsAsync(storedRate);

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
            _mockRepository.Setup(r => r.GetLatestActiveRateAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync((ExchangeRate?)null);

            // Act
            var result = await _service.ConvertCurrencyAsync(100m, "XXX", "YYY");

            // Assert
            Assert.That(result, Is.EqualTo(100m)); // Should return original amount when conversion fails

            // Verify warning was logged
            _mockLogger.Verify(
                l => l.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v!.ToString()!.Contains("Cannot convert")),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_NoRatesInDatabase_ReturnsTrue()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetLatestActiveFetchedAtAsync()).ReturnsAsync((DateTimeOffset?)null);

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_RecentRates_ReturnsFalse()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetLatestActiveFetchedAtAsync())
                .ReturnsAsync(DateTimeOffset.UtcNow.AddHours(-1)); // Recent

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task ShouldUpdateRatesAsync_OldRates_ReturnsTrue()
        {
            // Arrange
            _mockRepository.Setup(r => r.GetLatestActiveFetchedAtAsync())
                .ReturnsAsync(DateTimeOffset.UtcNow.AddDays(-1)); // Old

            // Act
            var result = await _service.ShouldUpdateRatesAsync();

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task GetRateOnAsync_CachesHistoricalQuotes_AndAvoidsDuplicateQueries()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var db = new AppDbContext(options);
            var fetchedAt = new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero);
            db.ExchangeRates.Add(new ExchangeRate
            {
                FromCurrency = "USD",
                ToCurrency = "MYR",
                Rate = 4.25m,
                IsActive = false,
                FetchedAt = fetchedAt
            });
            await db.SaveChangesAsync();

            using var memoryCache = new MemoryCache(new MemoryCacheOptions { SizeLimit = 1024 });
            var cache = new MemoryCacheService(memoryCache, NullLogger<MemoryCacheService>.Instance);
            _mockRepository.Setup(r => r.GetQueryable()).Returns(() => db.ExchangeRates);

            var service = new CurrencyRateService(
                _mockRepository.Object,
                _mockHttpClient.Object,
                _mockConfiguration.Object,
                _mockLogger.Object,
                cacheService: cache);

            var date = new DateOnly(2025, 6, 15);
            var first = await service.GetRateOnAsync("USD", "MYR", date);
            var second = await service.GetRateOnAsync("usd", "myr", date);

            Assert.That(first, Is.Not.Null);
            Assert.That(first!.Rate, Is.EqualTo(4.25m));
            Assert.That(first.FetchedAt, Is.EqualTo(fetchedAt));
            Assert.That(second, Is.EqualTo(first));
            _mockRepository.Verify(r => r.GetQueryable(), Times.Once);
        }
    }
}