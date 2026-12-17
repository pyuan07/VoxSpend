using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class CurrencyRateMetadataTests
{
    private Mock<IExchangeRateRepository> _repository = null!;

    private CurrencyRateService Create(params string[] supported)
    {
        var settings = new Dictionary<string, string?>();
        for (var i = 0; i < supported.Length; i++)
            settings[$"ExchangeRates:SupportedCurrencies:{i}"] = supported[i];
        var config = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new CurrencyRateService(_repository.Object, new HttpClient(), config, NullLogger<CurrencyRateService>.Instance);
    }

    [SetUp]
    public void SetUp() => _repository = new Mock<IExchangeRateRepository>();

    [Test]
    public async Task GetLastUpdatedAtAsync_UsesTheDirectPairFirst()
    {
        var fetched = DateTimeOffset.UtcNow.AddHours(-2);
        _repository.Setup(r => r.GetLatestActiveRateAsync("USD", "MYR"))
            .ReturnsAsync(new ExchangeRate { FromCurrency = "USD", ToCurrency = "MYR", FetchedAt = fetched });

        (await Create().GetLastUpdatedAtAsync("usd", "myr")).Should().Be(fetched);
    }

    [Test]
    public async Task GetLastUpdatedAtAsync_FallsBackToTheReversePair()
    {
        var fetched = DateTimeOffset.UtcNow.AddHours(-3);
        _repository.Setup(r => r.GetLatestActiveRateAsync("MYR", "USD"))
            .ReturnsAsync(new ExchangeRate { FromCurrency = "MYR", ToCurrency = "USD", FetchedAt = fetched });

        (await Create().GetLastUpdatedAtAsync("USD", "MYR")).Should().Be(fetched);
    }

    [Test]
    public async Task GetLastUpdatedAtAsync_WithoutAPair_ReturnsTheNewestFetch()
    {
        var fetched = DateTimeOffset.UtcNow.AddHours(-1);
        _repository.Setup(r => r.GetLatestActiveFetchedAtAsync()).ReturnsAsync(fetched);

        (await Create().GetLastUpdatedAtAsync()).Should().Be(fetched);
        (await Create().GetLastUpdatedAtAsync("USD", "USD")).Should().Be(fetched);
    }

    [Test]
    public async Task GetLastUpdatedAtAsync_WithNoRates_ReturnsNull()
    {
        (await Create().GetLastUpdatedAtAsync("USD", "MYR")).Should().BeNull();
    }

    [Test]
    public async Task GetActiveRateCountAsync_CountsTheRepository()
    {
        _repository.Setup(r => r.CountAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ExchangeRate, bool>>>()))
            .ReturnsAsync(7);

        (await Create().GetActiveRateCountAsync()).Should().Be(7);
    }

    [Test]
    public async Task GetSupportedCurrenciesAsync_NormalizesDeduplicatesAndAlwaysIncludesEur()
    {
        var currencies = await Create(" usd", "EUR", "USD", "myr", "").GetSupportedCurrenciesAsync();

        currencies.Should().Equal("USD", "MYR", "EUR");
    }
}
