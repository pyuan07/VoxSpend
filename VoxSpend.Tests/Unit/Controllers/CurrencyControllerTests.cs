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
        private Mock<ILogger<CurrencyController>> _mockLogger;
        private CurrencyController _controller;
        private readonly Guid _testUserId = Guid.NewGuid();

        [SetUp]
        public void Setup()
        {
            _mockCurrencyRateService = new Mock<ICurrencyRateService>();
            _mockLogger = new Mock<ILogger<CurrencyController>>();
            
            _controller = new CurrencyController(_mockCurrencyRateService.Object, _mockLogger.Object);
            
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.AreEqual(1.0m, response.Data!.Rate);
            Assert.IsTrue(response.Data.IsAvailable);
            Assert.AreEqual(currency, response.Data.FromCurrency);
            Assert.AreEqual(currency, response.Data.ToCurrency);
            Assert.AreEqual("Same currency", response.Data.Source);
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

            // Act
            var result = await _controller.GetExchangeRate(fromCurrency, toCurrency);

            // Assert
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.AreEqual(expectedRate, response.Data!.Rate);
            Assert.IsTrue(response.Data.IsAvailable);
            Assert.AreEqual(fromCurrency, response.Data.FromCurrency);
            Assert.AreEqual(toCurrency, response.Data.ToCurrency);
            Assert.AreEqual("fixer.io", response.Data.Source);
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.IsNull(response.Data!.Rate);
            Assert.IsFalse(response.Data.IsAvailable);
            Assert.AreEqual("Not available", response.Data.Source);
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Invalid currency codes provided", response.Message);
        }

        [Test]
        public async Task GetExchangeRate_ServiceThrowsException_ReturnsBadRequest()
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
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateResponse>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.AreEqual("Failed to retrieve exchange rate", response.Message);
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.IsFalse(response.Data!.Updated);
            Assert.AreEqual(0, response.Data.RatesCount);
            Assert.IsTrue(response.Data.Message.Contains("no update needed"));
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

            // Act
            var result = await _controller.UpdateExchangeRates();

            // Assert
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.IsTrue(response.Data!.Updated);
            Assert.IsTrue(response.Data.Message.Contains("updated successfully"));
            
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
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)okResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.IsFalse(response.Data!.Updated);
            Assert.IsTrue(response.Data.Message.Contains("Failed to update"));
        }

        [Test]
        public async Task UpdateExchangeRates_ServiceThrowsException_ReturnsBadRequest()
        {
            // Arrange
            _mockCurrencyRateService
                .Setup(s => s.ShouldUpdateRatesAsync())
                .ThrowsAsync(new Exception("Service error"));

            // Act
            var result = await _controller.UpdateExchangeRates();

            // Assert
            Assert.IsInstanceOf<BadRequestObjectResult>(result.Result);
            var badResult = (BadRequestObjectResult)result.Result!;
            var response = (ApiResponse<ExchangeRateUpdateResult>)badResult.Value!;
            
            Assert.IsFalse(response.Success);
            Assert.IsFalse(response.Data!.Updated);
            Assert.AreEqual("Failed to update exchange rates", response.Message);
        }

        [Test]
        public async Task GetSupportedCurrencies_ReturnsListOfCurrencies()
        {
            // Act
            var result = await _controller.GetSupportedCurrencies();

            // Assert
            Assert.IsInstanceOf<OkObjectResult>(result.Result);
            var okResult = (OkObjectResult)result.Result!;
            var response = (ApiResponse<SupportedCurrenciesResponse>)okResult.Value!;
            
            Assert.IsTrue(response.Success);
            Assert.IsNotNull(response.Data!.Currencies);
            Assert.Greater(response.Data.Currencies.Length, 0);
            Assert.Contains("USD", response.Data.Currencies);
            Assert.Contains("EUR", response.Data.Currencies);
            Assert.Contains("SGD", response.Data.Currencies);
            Assert.Contains("MYR", response.Data.Currencies);
            Assert.AreEqual(response.Data.Currencies.Length, response.Data.TotalCount);
        }

        [TearDown]
        public void TearDown()
        {
            _controller?.Dispose();
        }
    }
}