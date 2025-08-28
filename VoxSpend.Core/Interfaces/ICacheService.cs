using System;
using System.Threading.Tasks;

namespace VoxSpend.Core.Interfaces;

/// <summary>
/// Interface for caching service supporting both sync and async operations
/// </summary>
public interface ICacheService
{
    #region Async Operations

    /// <summary>
    /// Get cached item by key asynchronously
    /// </summary>
    /// <typeparam name="T">Type of cached item</typeparam>
    /// <param name="key">Cache key</param>
    /// <returns>Cached item or default value</returns>
    Task<T?> GetAsync<T>(string key) where T : class;

    /// <summary>
    /// Set item in cache with expiration asynchronously
    /// </summary>
    /// <typeparam name="T">Type of item to cache</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Item to cache</param>
    /// <param name="expiration">Cache expiration time</param>
    Task SetAsync<T>(string key, T value, TimeSpan expiration) where T : class;

    /// <summary>
    /// Remove item from cache asynchronously
    /// </summary>
    /// <param name="key">Cache key</param>
    Task RemoveAsync(string key);

    /// <summary>
    /// Remove all items with keys matching the pattern asynchronously
    /// </summary>
    /// <param name="pattern">Pattern to match keys (supports wildcards)</param>
    Task RemoveByPatternAsync(string pattern);

    /// <summary>
    /// Check if key exists in cache asynchronously
    /// </summary>
    /// <param name="key">Cache key</param>
    /// <returns>True if key exists</returns>
    Task<bool> ExistsAsync(string key);

    #endregion

    #region Synchronous Operations (for Auth Service compatibility)

    /// <summary>
    /// Sets a cache entry with expiration time
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Value to cache</param>
    /// <param name="expiry">Expiration time</param>
    void Set<T>(string key, T value, TimeSpan expiry);

    /// <summary>
    /// Gets a cached value
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <returns>Cached value or default if not found</returns>
    T? Get<T>(string key);

    /// <summary>
    /// Tries to get a cached value
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Output parameter for the cached value</param>
    /// <returns>True if value exists, false otherwise</returns>
    bool TryGetValue<T>(string key, out T? value);

    /// <summary>
    /// Removes a cache entry synchronously
    /// </summary>
    /// <param name="key">Cache key to remove</param>
    void Remove(string key);

    /// <summary>
    /// Checks if a key exists in cache synchronously
    /// </summary>
    /// <param name="key">Cache key</param>
    /// <returns>True if key exists</returns>
    bool Exists(string key);

    #endregion

    #region Monitoring and Management

    /// <summary>
    /// Gets cache statistics for monitoring
    /// </summary>
    /// <returns>Cache statistics</returns>
    CacheStatistics GetStatistics();

    /// <summary>
    /// Clears all cache entries (use with caution)
    /// </summary>
    void Clear();

    #endregion
}

/// <summary>
/// Cache statistics for monitoring and debugging
/// </summary>
public class CacheStatistics
{
    public long Hits { get; set; }
    public long Misses { get; set; }
    public long TotalAccesses { get; set; }
    public double HitRate => TotalAccesses > 0 ? (double)Hits / TotalAccesses * 100 : 0;
    public int CurrentEntryCount { get; set; }
    public long TotalEvictions { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}