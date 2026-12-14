using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class MemoryCacheServiceTests
{
    [Test]
    public async Task RemoveByPattern_RemovesOnlyMatchingKeys()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new MemoryCacheService(memory, NullLogger<MemoryCacheService>.Instance);
        await cache.SetAsync("rates_USD", "1", TimeSpan.FromMinutes(5));
        await cache.SetAsync("rates_EUR", "2", TimeSpan.FromMinutes(5));
        await cache.SetAsync("pwreset_abc", "3", TimeSpan.FromMinutes(5));

        await cache.RemoveByPatternAsync("rates_*");

        (await cache.GetAsync<string>("rates_USD")).Should().BeNull();
        (await cache.GetAsync<string>("rates_EUR")).Should().BeNull();
        (await cache.GetAsync<string>("pwreset_abc")).Should().Be("3");
    }

    [Test]
    public async Task SetAsync_ReplacingExistingKey_KeepsKeyTrackedForPatternRemoval()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new MemoryCacheService(memory, NullLogger<MemoryCacheService>.Instance);

        await cache.SetAsync("rates_USD", "1", TimeSpan.FromMinutes(5));
        await cache.SetAsync("rates_USD", "2", TimeSpan.FromMinutes(5));

        await cache.RemoveByPatternAsync("rates_*");

        (await cache.GetAsync<string>("rates_USD")).Should().BeNull();
    }
}
