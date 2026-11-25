using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text.Json;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services;

/// <summary>
/// Enhanced memory cache implementation with statistics tracking and proper lifecycle management
/// </summary>
public class MemoryCacheService : ICacheService, IDisposable
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<MemoryCacheService> _logger;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _cacheKeys;
    
    // Statistics tracking
    private long _hits = 0;
    private long _misses = 0;
    private long _evictions = 0;
    private bool _disposed = false;

    public MemoryCacheService(IMemoryCache memoryCache, ILogger<MemoryCacheService> logger)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _cacheKeys = new ConcurrentDictionary<string, DateTimeOffset>();
    }

    public Task<T?> GetAsync<T>(string key) where T : class
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out var cachedValue))
            {
                Interlocked.Increment(ref _hits);
                _logger.LogDebug("Cache hit for key: {Key}", key);
                
                // Check the direct type first: SetAsync stores strings as-is, so GetAsync<string>
                // must not try to parse them as JSON
                if (cachedValue is T directValue)
                {
                    return Task.FromResult<T?>(directValue);
                }

                if (cachedValue is string jsonString)
                {
                    var deserializedValue = JsonSerializer.Deserialize<T>(jsonString);
                    return Task.FromResult(deserializedValue);
                }
            }

            Interlocked.Increment(ref _misses);
            _logger.LogDebug("Cache miss for key: {Key}", key);
            return Task.FromResult<T?>(null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving from cache for key: {Key}", key);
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
                Priority = CacheItemPriority.Normal,
                Size = 1
            };

            // Register callback to remove from tracking when item expires
            options.RegisterPostEvictionCallback((evictedKey, evictedValue, reason, state) =>
            {
                _cacheKeys.TryRemove(evictedKey.ToString() ?? string.Empty, out _);
                Interlocked.Increment(ref _evictions);
                _logger.LogDebug("Cache item evicted: {Key}, Reason: {Reason}", evictedKey, reason);
            });

            // Serialize complex objects to JSON for consistent storage
            object cacheValue = value is string stringValue ? stringValue : JsonSerializer.Serialize(value);
            
            _memoryCache.Set(key, cacheValue, options);
            _cacheKeys.TryAdd(key, DateTimeOffset.UtcNow.Add(expiration));
            
            _logger.LogDebug("Cache item set: {Key}, Expiration: {Expiration}", key, expiration);
            
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cache for key: {Key}", key);
            return Task.CompletedTask;
        }
    }

    public Task RemoveAsync(string key)
    {
        try
        {
            _memoryCache.Remove(key);
            _cacheKeys.TryRemove(key, out _);
            _logger.LogDebug("Cache item removed: {Key}", key);
            
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing from cache for key: {Key}", key);
            return Task.CompletedTask;
        }
    }

    public Task RemoveByPatternAsync(string pattern)
    {
        try
        {
            // Convert simple wildcard pattern to regex-like matching
            var regex = new System.Text.RegularExpressions.Regex(
                "^" + System.Text.RegularExpressions.Regex.Escape(pattern).Replace("\\*", ".*") + "$");

            var keysToRemove = _cacheKeys.Keys
                .Where(key => regex.IsMatch(key))
                .ToList();

            foreach (var key in keysToRemove)
            {
                _memoryCache.Remove(key);
                _cacheKeys.TryRemove(key, out _);
            }

            _logger.LogDebug("Cache items removed by pattern: {Pattern}, Count: {Count}", pattern, keysToRemove.Count);
            
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing from cache by pattern: {Pattern}", pattern);
            return Task.CompletedTask;
        }
    }

    public Task<bool> ExistsAsync(string key)
    {
        try
        {
            var exists = _memoryCache.TryGetValue(key, out _);
            return Task.FromResult(exists);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking cache existence for key: {Key}", key);
            return Task.FromResult(false);
        }
    }

    #region Synchronous Operations (for AuthService compatibility)

    public void Set<T>(string key, T value, TimeSpan expiry)
    {
        try
        {
            var options = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = expiry,
                Priority = CacheItemPriority.High, // Auth tokens are high priority
                Size = 1 // Help with cache size tracking
            };

            // Register callback for eviction tracking
            options.RegisterPostEvictionCallback((evictedKey, evictedValue, reason, state) =>
            {
                _cacheKeys.TryRemove(evictedKey.ToString() ?? string.Empty, out _);
                Interlocked.Increment(ref _evictions);
                _logger.LogDebug("Auth cache item evicted: {Key}, Reason: {Reason}", evictedKey, reason);
            });

            _memoryCache.Set(key, value, options);
            _cacheKeys.TryAdd(key, DateTimeOffset.UtcNow.Add(expiry));
            
            _logger.LogDebug("Auth cache item set: {Key}, Expiry: {Expiry}", key, expiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting auth cache for key: {Key}", key);
        }
    }

    public T? Get<T>(string key)
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out var cachedValue))
            {
                Interlocked.Increment(ref _hits);
                _logger.LogDebug("Auth cache hit for key: {Key}", key);
                
                if (cachedValue is T value)
                {
                    return value;
                }
            }

            Interlocked.Increment(ref _misses);
            _logger.LogDebug("Auth cache miss for key: {Key}", key);
            return default(T);
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _misses);
            _logger.LogError(ex, "Error retrieving auth cache for key: {Key}", key);
            return default(T);
        }
    }

    public bool TryGetValue<T>(string key, out T? value)
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out var cachedValue) && cachedValue is T typedValue)
            {
                Interlocked.Increment(ref _hits);
                value = typedValue;
                return true;
            }

            Interlocked.Increment(ref _misses);
            value = default(T);
            return false;
        }
        catch (Exception ex)
        {
            Interlocked.Increment(ref _misses);
            _logger.LogError(ex, "Error trying to get auth cache value for key: {Key}", key);
            value = default(T);
            return false;
        }
    }

    public void Remove(string key)
    {
        try
        {
            _memoryCache.Remove(key);
            _cacheKeys.TryRemove(key, out _);
            _logger.LogDebug("Auth cache item removed: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing auth cache for key: {Key}", key);
        }
    }

    public bool Exists(string key)
    {
        try
        {
            return _memoryCache.TryGetValue(key, out _);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking auth cache existence for key: {Key}", key);
            return false;
        }
    }

    #endregion

    #region Monitoring and Management

    public CacheStatistics GetStatistics()
    {
        return new CacheStatistics
        {
            Hits = Interlocked.Read(ref _hits),
            Misses = Interlocked.Read(ref _misses),
            TotalAccesses = Interlocked.Read(ref _hits) + Interlocked.Read(ref _misses),
            CurrentEntryCount = _cacheKeys.Count,
            TotalEvictions = Interlocked.Read(ref _evictions),
            LastUpdated = DateTime.UtcNow
        };
    }

    public void Clear()
    {
        try
        {
            // Note: IMemoryCache doesn't have a Clear method, so we remove tracked keys
            var keysToRemove = _cacheKeys.Keys.ToList();
            foreach (var key in keysToRemove)
            {
                _memoryCache.Remove(key);
                _cacheKeys.TryRemove(key, out _);
            }
            
            _logger.LogWarning("Cache cleared - {Count} items removed", keysToRemove.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error clearing cache");
        }
    }

    #endregion

    #region IDisposable Implementation

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            try
            {
                _cacheKeys?.Clear();
                // Note: Don't dispose _memoryCache as it's managed by DI container
                _logger.LogDebug("MemoryCacheService disposed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error disposing MemoryCacheService");
            }
            finally
            {
                _disposed = true;
            }
        }
    }

    #endregion
}