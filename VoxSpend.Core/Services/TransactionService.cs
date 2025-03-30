using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Exceptions;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Implementation of the Transaction service
    /// </summary>
    public class TransactionService : ITransactionService
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly ICategoryService _categoryService;
        private readonly IMapper _mapper;

        public TransactionService(ITransactionRepository transactionRepository, ICategoryService categoryService, IMapper mapper)
        {
            _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Get filtered, sorted, and paginated Transactions
        /// </summary>
        public async Task<PagedResult<TransactionDto>> GetTransactionsAsync(TransactionFilterSpecification filter)
        {
            var query = _transactionRepository.GetQueryable();
            query = filter.ApplyTo(query);

            // Get all transactions for the user - we'll filter by date in memory
            var allUserTransactions = await query
                .Include(e => e.Category)
                .ToListAsync();

            // Apply date filtering in memory
            var dateFilteredTransactions = filter.ApplyDateFiltering(allUserTransactions);

            // Get total count after date filtering
            var totalCount = dateFilteredTransactions.Count;

            // Apply paging in memory
            var skip = (filter.Page - 1) * filter.PageSize;
            var pagedTransactions = dateFilteredTransactions
                .Skip(skip)
                .Take(filter.PageSize)
                .ToList();

            // Apply in-memory sorting for DateTimeOffset fields
            var sortedTransactions = filter.ApplySortingInMemory(pagedTransactions);

            var transactionDtos = sortedTransactions.Select(e => e.MapTo<Transaction, TransactionDto>(_mapper)).ToList();

            return new PagedResult<TransactionDto>
            {
                Items = transactionDtos,
                Pagination = new PaginationMetadata
                {
                    TotalCount = totalCount,
                    Page = filter.Page,
                    PageSize = filter.PageSize,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize)
                }
            };
        }

        public async Task<Transaction> GetTransactionByIdAsync(int id, Guid userId)
        {
            var Transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id);

            if (Transaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }

            if (Transaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to access this Transaction");
            }

            return Transaction;
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByDateRangeAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            return await _transactionRepository.GetTransactionsByDateRangeAsync(userId, startDate, endDate);
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByCategoryAsync(Guid userId, int categoryId)
        {
            return await _transactionRepository.GetTransactionsByCategoryAsync(userId, categoryId);
        }

        public async Task<Transaction> CreateTransactionAsync(CreateTransactionDto createTransactionDto, Guid userId)
        {
            var category = await _categoryService.GetCategoryByIdAsync(createTransactionDto.CategoryId);
            if (category == null)
            {
                throw new ValidationException($"Category with ID {createTransactionDto.CategoryId} does not exist");
            }

            var transactionEntity = createTransactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);

            transactionEntity.UserId = userId;
            // Only set the CategoryId to avoid entity tracking conflicts
            transactionEntity.CategoryId = category.Id;
            transactionEntity.Category = null;

            return await _transactionRepository.AddAsync(transactionEntity);
        }

        public async Task<IEnumerable<Transaction>> CreateTransactionByBatchAsync(IEnumerable<CreateTransactionDto> createTransactionDtos, Guid userId)
        {
            if (createTransactionDtos == null || !createTransactionDtos.Any())
            {
                throw new ValidationException("No transactions provided for batch creation");
            }

            var createdTransactions = new List<Transaction>();
            var validationErrors = new List<string>();

            // Pre-validate all categories to avoid multiple database calls
            var uniqueCategoryIds = createTransactionDtos.Select(dto => dto.CategoryId).Distinct().ToList();
            var categoryDictionary = new Dictionary<int, bool>();
            
            foreach (var categoryId in uniqueCategoryIds)
            {
                var category = await _categoryService.GetCategoryByIdAsync(categoryId);
                categoryDictionary[categoryId] = category != null;
            }

            // Process each transaction
            foreach (var transactionDto in createTransactionDtos)
            {
                if (!categoryDictionary[transactionDto.CategoryId])
                {
                    validationErrors.Add($"Category with ID {transactionDto.CategoryId} does not exist");
                    continue;
                }

                var transactionEntity = transactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);
                transactionEntity.UserId = userId;
                transactionEntity.CategoryId = transactionDto.CategoryId;
                transactionEntity.Category = null;
                
                createdTransactions.Add(transactionEntity);
            }

            // If any validation errors occurred, throw exception
            if (validationErrors.Any())
            {
                throw new ValidationException($"Validation errors occurred during batch creation: {string.Join(", ", validationErrors)}");
            }

            // Add all transactions in a single operation
            return await _transactionRepository.AddRangeAsync(createdTransactions);
        }

        public async Task<Transaction> UpdateTransactionAsync(long id, UpdateTransactionDto updateTransactionDto, Guid userId)
        {
            var existingTransaction = await _transactionRepository.GetByIdAsync(id);
            if (existingTransaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }
            if (existingTransaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to update this Transaction");
            }

            var category = await _categoryService.GetCategoryByIdAsync(updateTransactionDto.CategoryId);
            if (category == null)
            {
                throw new ValidationException($"Category with ID {updateTransactionDto.CategoryId} does not exist or is not accessible");
            }

            existingTransaction.Amount = updateTransactionDto.Amount;
            existingTransaction.Description = updateTransactionDto.Description;
            existingTransaction.TransactionDate = updateTransactionDto.TransactionDate;
            existingTransaction.Category.Id = updateTransactionDto.CategoryId;
            existingTransaction.Notes = updateTransactionDto.Notes;
            existingTransaction.UpdatedAt = DateTime.UtcNow;

            await _transactionRepository.UpdateAsync(existingTransaction);
            return existingTransaction;
        }

        public async Task<bool> DeleteTransactionAsync(long id, Guid userId)
        {
            var Transaction = await _transactionRepository.FirstOrDefaultAsync(e => e.Id == id);

            if (Transaction == null)
            {
                throw new EntityNotFoundException(typeof(Transaction), id);
            }

            if (Transaction.UserId != userId)
            {
                throw new UnauthorizedException("You are not authorized to delete this Transaction");
            }

            await _transactionRepository.DeleteAsync(Transaction);
            return true;
        }

        public async Task<IEnumerable<Transaction>> SearchTransactionsAsync(Guid userId, string searchTerm)
        {
            return await _transactionRepository.SearchTransactionsAsync(userId, searchTerm);
        }

        public async Task<IDictionary<string, decimal>> GetTransactionSummaryByCategoryAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            return await _transactionRepository.GetTransactionSummaryByCategoryAsync(userId, startDate, endDate);
        }

        public async Task<IDictionary<DateTime, decimal>> GetTransactionSummaryByTimeAsync(Guid userId, DateTime startDate, DateTime endDate, string groupBy = "daily")
        {
            return await _transactionRepository.GetTransactionSummaryByTimeAsync(userId, startDate, endDate, groupBy);
        }
    }
}