using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Security.Claims;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.Tests.Unit.Controllers
{
    [TestFixture]
    public class CurrencyControllerTests
    {
        private Mock<ICurrencyRateService> _mockCurrencyRateService;
        private CurrencyController _controller;
        private readonly Guid _testUserId = Guid.NewGuid();

        [SetUp]
        public void Setup()
        {
            _mockCurrencyRateService = new Mock<ICurrencyRateService>();
            
            _controller = new CurrencyController(_mockCurrencyRateService.Object);
            
            // Setup user context for authorization
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, _testUserId.ToString())
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            var principal = new ClaimsPrincipal(identity);
            
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            };
        }

        [Test]
        public async Task GetExchangeRate_SameCurrency_ReturnsOneToOneRate()
        {
            // Arrange
            const string currency = "USD";

            // Act
            var result = await _controller.GetExchangeRate(currency, currency);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Rate, Is.EqualTo(1.0m));
            Assert.That(response.Data.IsAvailable, Is.True);
            Assert.That(response.Data.FromCurrency, Is.EqualTo(currency));
            Assert.That(response.Data.ToCurrency, Is.EqualTo(currency));
            Assert.That(response.Data.Source, Is.EqualTo("Same currency"));
        }

        [Test]
        public async Task GetExchangeRate_ValidCurrencies_ReturnsRate()
        {
            // Arrange
            const string fromCurrency = "SGD";
            const string toCurrency = "MYR";
            const decimal expectedRate = 3.287m;
            
            _mockCurrencyRateService
                .Setup(s => s.GetExchangeRateAsync(fromCurrency, toCurrency))
                .ReturnsAsync(expectedRate);
            _mockCurrencyRateService
                .Setup(s => s.GetLastUpdatedAtAsync(fromCurrency, toCurrency))
                .ReturnsAsync(DateTimeOffset.UtcNow.AddHours(-2));

            // Act
            var result = await _controller.GetExchangeRate(fromCurrency, toCurrency);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Rate, Is.EqualTo(expectedRate));
            Assert.That(response.Data.IsAvailable, Is.True);
            Assert.That(response.Data.FromCurrency, Is.EqualTo(fromCurrency));
            Assert.That(response.Data.ToCurrency, Is.EqualTo(toCurrency));
            Assert.That(response.Data.Source, Is.EqualTo("fixer.io"));
        }

        [Test]
        public async Task GetExchangeRate_NoRateAvailable_ReturnsUnavailable()
        {
            // Arrange
            const string fromCurrency = "XXX";
            const string toCurrency = "YYY";
            
            _mockCurrencyRateService
                .Setup(s => s.GetExchangeRateAsync(fromCurrency, toCurrency))
                .ReturnsAsync((decimal?)null);

            // Act
            var result = await _controller.GetExchangeRate(fromCurrency, toCurrency);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Rate, Is.Null);
            Assert.That(response.Data.IsAvailable, Is.False);
            Assert.That(response.Data.Source, Is.EqualTo("Not available"));
        }

        [Test]
        public async Task GetExchangeRate_InvalidCurrency_ReturnsBadRequest()
        {
            // Arrange
            const string invalidCurrency = "";
            const string validCurrency = "USD";

            // Act
            var result = await _controller.GetExchangeRate(invalidCurrency, validCurrency);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<BadRequestObjectResult>());
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)badResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Invalid currency codes provided"));
        }

        [Test]
        public async Task GetExchangeRate_ServiceThrowsException_ReturnsServerError()
        {
            // Arrange
            const string fromCurrency = "USD";
            const string toCurrency = "EUR";

            _mockCurrencyRateService
                .Setup(s => s.GetExchangeRateAsync(fromCurrency, toCurrency))
                .ThrowsAsync(new Exception("Service error"));

            // Act
            var result = await _controller.GetExchangeRate(fromCurrency, toCurrency);

            // Assert
            Assert.That(result.Result, Is.InstanceOf<ObjectResult>());
            var objectResult = (ObjectResult)result.Result!;
            Assert.That(objectResult.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
            var response = (ApiResponse)objectResult.Value!;

            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Failed to retrieve exchange rate"));
        }

        [Test]
        public async Task UpdateExchangeRates_RatesAreCurrent_ReturnsNoUpdateNeeded()
        {
            // Arrange
            _mockCurrencyRateService
                .Setup(s => s.ShouldUpdateRatesAsync())
                .ReturnsAsync(false);

            // Act
            var result = await _controller.UpdateExchangeRates();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Updated, Is.False);
            Assert.That(response.Data.RatesCount, Is.EqualTo(0));
            Assert.That(response.Data.Message.Contains("no update needed"), Is.True);
        }

        [Test]
        public async Task UpdateExchangeRates_UpdateSuccessful_ReturnsSuccess()
        {
            // Arrange
            _mockCurrencyRateService
                .Setup(s => s.ShouldUpdateRatesAsync())
                .ReturnsAsync(true);
            
            _mockCurrencyRateService
                .Setup(s => s.UpdateExchangeRatesAsync())
                .ReturnsAsync(true);
            _mockCurrencyRateService
                .Setup(s => s.GetActiveRateCountAsync())
                .ReturnsAsync(42);

            // Act
            var result = await _controller.UpdateExchangeRates();
            
            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Updated, Is.True);
            Assert.That(response.Data.RatesCount, Is.EqualTo(42));
            Assert.That(response.Data.Message.Contains("updated successfully"), Is.True);
            
            // Verify service calls
            _mockCurrencyRateService.Verify(s => s.ShouldUpdateRatesAsync(), Times.Once);
            _mockCurrencyRateService.Verify(s => s.UpdateExchangeRatesAsync(), Times.Once);
        }

        [Test]
        public async Task UpdateExchangeRates_UpdateFailed_ReturnsFailure()
        {
            // Arrange
            _mockCurrencyRateService
                .Setup(s => s.ShouldUpdateRatesAsync())
                .ReturnsAsync(true);
            
            _mockCurrencyRateService
                .Setup(s => s.UpdateExchangeRatesAsync())
                .ReturnsAsync(false);

            // Act
            var result = await _controller.UpdateExchangeRates();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.That(response.Success, Is.False);
            Assert.That(response.Data!.Updated, Is.False);
            Assert.That(response.Data.Message.Contains("Failed to update"), Is.True);
        }

        [Test]
        public async Task UpdateExchangeRates_ServiceThrowsException_ReturnsServerError()
        {
            // Arrange
            _mockCurrencyRateService
                .Setup(s => s.ShouldUpdateRatesAsync())
                .ThrowsAsync(new Exception("Service error"));

            // Act
            var result = await _controller.UpdateExchangeRates();

            // Assert
            Assert.That(result.Result, Is.InstanceOf<ObjectResult>());
            var objectResult = (ObjectResult)result.Result!;
            Assert.That(objectResult.StatusCode, Is.EqualTo(StatusCodes.Status500InternalServerError));
            var response = (ApiResponse)objectResult.Value!;

            Assert.That(response.Success, Is.False);
            Assert.That(response.Message, Is.EqualTo("Failed to update exchange rates"));
        }

        [Test]
        public async Task GetSupportedCurrencies_ReturnsListOfCurrencies()
        {
            var expectedTimestamp = DateTimeOffset.UtcNow.AddHours(-1);
            _mockCurrencyRateService
                .Setup(s => s.GetSupportedCurrenciesAsync())
                .ReturnsAsync(new[] { "USD", "EUR", "SGD", "MYR" });
            _mockCurrencyRateService
                .Setup(s => s.GetLastUpdatedAtAsync(null, null))
                .ReturnsAsync(expectedTimestamp);

            // Act
            var result = await _controller.GetSupportedCurrencies();
            
            // Assert
            Assert.That(result.Result, Is.InstanceOf<OkObjectResult>());
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<SupportedCurrenciesResponse>)okResult.Value!;
            
            Assert.That(response.Success, Is.True);
            Assert.That(response.Data!.Currencies, Is.Not.Null);
            Assert.That(response.Data.Currencies.Length, Is.GreaterThan(0));
            Assert.Contains("USD", response.Data.Currencies);
            Assert.Contains("EUR", response.Data.Currencies);
            Assert.Contains("SGD", response.Data.Currencies);
            Assert.Contains("MYR", response.Data.Currencies);
            Assert.That(response.Data.TotalCount, Is.EqualTo(response.Data.Currencies.Length));
            Assert.That(response.Data.LastUpdated, Is.EqualTo(expectedTimestamp));
        }

    }
}