namespace VoxSpend.Data.Interfaces.Repositories
{
    /// <summary>Per-user daily counts of AI requests made on the server's key.</summary>
    public interface IAiDailyUsageRepository
    {
        /// <summary>
        /// Adds one to the user's count for <paramref name="day"/> if it is below <paramref name="limit"/>, in one
        /// atomic statement, so concurrent requests can't go over it. Returns false (nothing changed) at the limit.
        /// </summary>
        Task<bool> TryIncrementAsync(Guid userId, DateOnly day, int limit);

        /// <summary>Takes one back (never below zero), for a request that failed.</summary>
        Task DecrementAsync(Guid userId, DateOnly day);

        /// <summary>The user's count for <paramref name="day"/> (0 when there is no row).</summary>
        Task<int> GetCountAsync(Guid userId, DateOnly day);
    }
}
