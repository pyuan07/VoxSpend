namespace VoxSpend.Core.Interfaces;

/// <summary>
/// In-process cache for small, short-lived values (category lists, password-reset tokens).
/// </summary>
public interface ICacheService
{
    /// <summary>Gets the cached item, or null when it is missing or has expired.</summary>
    Task<T?> GetAsync<T>(string key) where T : class;

    /// <summary>Caches <paramref name="value"/> for <paramref name="expiration"/>.</summary>
    Task SetAsync<T>(string key, T value, TimeSpan expiration) where T : class;

    Task RemoveAsync(string key);

    /// <summary>Removes every item whose key matches <paramref name="pattern"/> (<c>*</c> is a wildcard).</summary>
    Task RemoveByPatternAsync(string pattern);
}
