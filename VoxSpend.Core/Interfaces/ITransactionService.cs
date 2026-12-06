using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;

namespace VoxSpend.Core.Interfaces;

public interface ITransactionService
{
    Task<Transaction> GetTransactionByIdAsync(long id, Guid userId);
    Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter);
    /// <summary>Count and per-currency income/expense of everything the filter matches (ignores paging).</summary>
    Task<TransactionTotalsDto> GetTotalsAsync(TransactionFilterSpecification filter);
    /// <summary>Transactions whose foreign amount was applied to their account 1:1 (see <see cref="CurrencyMismatchDto"/>).</summary>
    Task<IReadOnlyList<CurrencyMismatchDto>> FindCurrencyMismatchesAsync(Guid userId);
    /// <summary>Re-applies the given mismatches at their day's rate (balances corrected); returns how many were fixed.</summary>
    Task<int> FixCurrencyMismatchesAsync(Guid userId, IEnumerable<long> transactionIds);
    Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId);
    Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId);
    Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId);
    Task<bool> DeleteTransactionAsync(long id, Guid userId);
    Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm);
    Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter);
    Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter);
}
