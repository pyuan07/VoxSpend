using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Data.Repositories.Interfaces
{
    /// <summary>
    /// Repository interface for transfer operations
    /// </summary>
    public interface ITransferRepository : IRepository<TransferRecord>
    {
        /// <summary>
        /// Get transfer history for a user
        /// </summary>
        Task<IReadOnlyList<TransferRecord>> GetUserTransferHistoryAsync(Guid userId, int page = 1, int pageSize = 50);

        /// <summary>
        /// Get transfers involving a specific account
        /// </summary>
        Task<IReadOnlyList<TransferRecord>> GetAccountTransferHistoryAsync(Guid userId, int accountId);

        /// <summary>
        /// Get transfer statistics for a user
        /// </summary>
        Task<Dictionary<string, object>> GetTransferStatsAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null);
    }
}