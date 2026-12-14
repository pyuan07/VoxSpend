using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services;

/// <summary>
/// <see cref="ICacheService"/> over <see cref="IMemoryCache"/>. Keys are tracked so that
/// <see cref="RemoveByPatternAsync"/> can find them (IMemoryCache cannot enumerate its keys).
/// </summary>
public class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly ConcurrentDictionary<string, byte> _keys = new();

    public MemoryCacheService(IMemoryCache memoryCache, ILogger<MemoryCacheService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
    }

    public Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out var cachedValue))
            {
                // Check the direct type first: SetAsync stores strings as-is, so GetAsync<string>
                // must not try to parse them as JSON
                if (cachedValue is T directValue)
                {
                    return Task.FromResult<T?>(directValue);
                }

                if (cachedValue is string json)
                {
                    return Task.FromResult(JsonSerializer.Deserialize<T>(json));
                }
            }

            return Task.FromResult<T?>(null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving from cache for key: {Key}", SafeKey(key));
            return Task.FromResult<T?>(null);
        }
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiration) where T : class
    {
        try
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiration,
                Size = 1
            };
            options.RegisterPostEvictionCallback((evictedKey, _, reason, _) =>
            {
                if (reason != EvictionReason.Replaced)
                {
                    _keys.TryRemove(evictedKey.ToString() ?? string.Empty, out _);
                }
            });

            // Serialize complex objects to JSON for consistent storage
            object cacheValue = value is string stringValue ? stringValue : JsonSerializer.Serialize(value);

            _memoryCache.Set(key, cacheValue, options);
            _keys.TryAdd(key, 0);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cache for key: {Key}", SafeKey(key));
        }

        return Task.CompletedTask;
    }

    private static string SafeKey(string key) =>
        key.StartsWith("pwreset_", StringComparison.Ordinal) ? "pwreset_[redacted]" : key;

    public Task RemoveAsync(string key)
    {
        _memoryCache.Remove(key);
        _keys.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task RemoveByPatternAsync(string pattern)
    {
        var regex = new Regex("^" + Regex.Escape(pattern).Replace("\\*", ".*") + "$", RegexOptions.None, TimeSpan.FromSeconds(1));

        foreach (var key in _keys.Keys.Where(k => regex.IsMatch(k)).ToList())
        {
            _memoryCache.Remove(key);
            _keys.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }
}
