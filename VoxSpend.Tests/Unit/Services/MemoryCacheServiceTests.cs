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

    private sealed record SampleCachedEntry(decimal Rate, DateTimeOffset Timestamp);

    [Test]
    public async Task SetAsync_And_GetAsync_ComplexObject_RoundTripsDirectly()
    {
        using var memory = new MemoryCache(new MemoryCacheOptions());
        var cache = new MemoryCacheService(memory, NullLogger<MemoryCacheService>.Instance);
        var entry = new SampleCachedEntry(4.56m, new DateTimeOffset(2026, 3, 1, 12, 0, 0, TimeSpan.Zero));

        await cache.SetAsync("fx_entry", entry, TimeSpan.FromMinutes(5));
        var retrieved = await cache.GetAsync<SampleCachedEntry>("fx_entry");

        retrieved.Should().Be(entry);
        memory.TryGetValue("fx_entry", out var raw).Should().BeTrue();
        raw.Should().BeOfType<SampleCachedEntry>();
    }
}
