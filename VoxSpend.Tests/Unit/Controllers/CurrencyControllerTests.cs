using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.Tests.Unit.Controllers;

[TestFixture]
public class CurrencyControllerTests
{
    private Mock<ICurrencyRateService> _rateService = null!;
    private CurrencyController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _rateService = new Mock<ICurrencyRateService>();
        _controller = new CurrencyController(_rateService.Object);
    }

    [TestCase("", "USD")]
    [TestCase("USD", " ")]
    public async Task GetExchangeRate_WithBlankCurrencyCode_ReturnsBadRequest(string from, string to)
    {
        var result = await _controller.GetExchangeRate(from, to);

        var bad = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        var payload = bad.Value.Should().BeOfType<ApiResponse<ExchangeRateResponse>>().Subject;
        payload.Success.Should().BeFalse();
    }

    [Test]
    public async Task GetExchangeRate_WithSameCurrency_ReturnsOneWithoutCallingService()
    {
        var result = await _controller.GetExchangeRate("usd", "USD");

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateResponse>>().Subject;
        payload.Success.Should().BeTrue();
        payload.Data!.FromCurrency.Should().Be("USD");
        payload.Data.ToCurrency.Should().Be("USD");
        payload.Data.Rate.Should().Be(1.0m);
        payload.Data.IsAvailable.Should().BeTrue();
        _rateService.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetExchangeRate_WhenAvailable_ReturnsRateAndMetadata()
    {
        var updatedAt = DateTimeOffset.UtcNow.AddHours(-2);
        _rateService.Setup(s => s.GetExchangeRateAsync("USD", "MYR")).ReturnsAsync(4.45m);
        _rateService.Setup(s => s.GetLastUpdatedAtAsync("USD", "MYR")).ReturnsAsync(updatedAt);

        var result = await _controller.GetExchangeRate("usd", "myr");

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateResponse>>().Subject;
        payload.Data!.Rate.Should().Be(4.45m);
        payload.Data.IsAvailable.Should().BeTrue();
        payload.Data.Source.Should().Be("fixer.io");
        payload.Data.LastUpdated.Should().Be(updatedAt);
    }

    [Test]
    public async Task GetExchangeRate_WhenUnavailable_ReturnsIsAvailableFalse()
    {
        _rateService.Setup(s => s.GetExchangeRateAsync("USD", "XXX")).ReturnsAsync((decimal?)null);
        _rateService.Setup(s => s.GetLastUpdatedAtAsync("USD", "XXX")).ReturnsAsync((DateTimeOffset?)null);

        var result = await _controller.GetExchangeRate("USD", "XXX");

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateResponse>>().Subject;
        payload.Data!.Rate.Should().BeNull();
        payload.Data.IsAvailable.Should().BeFalse();
        payload.Data.Source.Should().Be("Not available");
    }

    [Test]
    public async Task UpdateExchangeRates_WhenCurrent_SkipsExternalUpdate()
    {
        _rateService.Setup(s => s.ShouldUpdateRatesAsync()).ReturnsAsync(false);

        var result = await _controller.UpdateExchangeRates();

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateUpdateResult>>().Subject;
        payload.Success.Should().BeTrue();
        payload.Data!.Updated.Should().BeFalse();
        _rateService.Verify(s => s.UpdateExchangeRatesAsync(), Times.Never);
    }

    [Test]
    public async Task UpdateExchangeRates_WhenUpdateSucceeds_ReturnsActiveRateCount()
    {
        _rateService.Setup(s => s.ShouldUpdateRatesAsync()).ReturnsAsync(true);
        _rateService.Setup(s => s.UpdateExchangeRatesAsync()).ReturnsAsync(true);
        _rateService.Setup(s => s.GetActiveRateCountAsync()).ReturnsAsync(150);

        var result = await _controller.UpdateExchangeRates();

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateUpdateResult>>().Subject;
        payload.Success.Should().BeTrue();
        payload.Data!.Updated.Should().BeTrue();
        payload.Data.RatesCount.Should().Be(150);
    }

    [Test]
    public async Task UpdateExchangeRates_WhenUpdateFails_ReturnsSuccessFalse()
    {
        _rateService.Setup(s => s.ShouldUpdateRatesAsync()).ReturnsAsync(true);
        _rateService.Setup(s => s.UpdateExchangeRatesAsync()).ReturnsAsync(false);

        var result = await _controller.UpdateExchangeRates();

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<ExchangeRateUpdateResult>>().Subject;
        payload.Success.Should().BeFalse();
        payload.Data!.Updated.Should().BeFalse();
        payload.Data.RatesCount.Should().Be(0);
    }

    [Test]
    public async Task GetSupportedCurrencies_ReturnsCurrenciesAndTotalCount()
    {
        var updatedAt = DateTimeOffset.UtcNow;
        _rateService.Setup(s => s.GetSupportedCurrenciesAsync()).ReturnsAsync(new[] { "USD", "MYR", "SGD" });
        _rateService.Setup(s => s.GetLastUpdatedAtAsync()).ReturnsAsync(updatedAt);

        var result = await _controller.GetSupportedCurrencies();

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<SupportedCurrenciesResponse>>().Subject;
        payload.Success.Should().BeTrue();
        payload.Data!.Currencies.Should().Equal("USD", "MYR", "SGD");
        payload.Data.TotalCount.Should().Be(3);
        payload.Data.LastUpdated.Should().Be(updatedAt);
    }

    [Test]
    public async Task Endpoints_WhenServiceThrows_Return500WithoutExceptionDetails()
    {
        var boom = new Exception("db connection string leaked");
        _rateService.Setup(s => s.GetExchangeRateAsync(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(boom);
        _rateService.Setup(s => s.ShouldUpdateRatesAsync()).ThrowsAsync(boom);
        _rateService.Setup(s => s.GetSupportedCurrenciesAsync()).ThrowsAsync(boom);

        var results = new ActionResult?[]
        {
            (await _controller.GetExchangeRate("USD", "MYR")).Result,
            (await _controller.UpdateExchangeRates()).Result,
            (await _controller.GetSupportedCurrencies()).Result,
        };

        foreach (var result in results)
        {
            var error = result.Should().BeOfType<ObjectResult>().Subject;
            error.StatusCode.Should().Be(500);
            error.Value.Should().BeAssignableTo<ApiResponse>()
                .Which.Message.Should().NotContain("leaked");
        }
    }
}
