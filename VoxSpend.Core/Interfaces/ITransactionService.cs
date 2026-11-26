using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;

namespace VoxSpend.Core.Interfaces;

public interface ITransactionService
{
    Task<Transaction> GetTransactionByIdAsync(long id, Guid userId);
    Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter);
    Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId);
    Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId);
    Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId);
    Task<bool> DeleteTransactionAsync(long id, Guid userId);
    Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm);
    Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter);
    Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter);
}
