using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Dtos;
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
        private readonly ITagService _tagService;
        private readonly IMapper _mapper;

        public TransactionService(ITransactionRepository transactionRepository, ICategoryService categoryService, ITagService tagService, IMapper mapper)
        {
            _transactionRepository = transactionRepository ?? throw new ArgumentNullException(nameof(transactionRepository));
            _categoryService = categoryService ?? throw new ArgumentNullException(nameof(categoryService));
            _tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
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
                .Include(e => e.TransactionTags)
                    .ThenInclude(tt => tt.Tag)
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

            // Validate tags if provided
            if (createTransactionDto.TagIds?.Any() == true)
            {
                var validTags = await _tagService.GetTagsByIdsAsync(createTransactionDto.TagIds, userId);
                if (validTags.Count() != createTransactionDto.TagIds.Count)
                {
                    throw new ValidationException("One or more tags are invalid or do not exist");
                }
            }

            var transactionEntity = createTransactionDto.MapTo<CreateTransactionDto, Transaction>(_mapper);

            transactionEntity.UserId = userId;
            // Only set the CategoryId to avoid entity tracking conflicts
            transactionEntity.CategoryId = category.Id;
            transactionEntity.Category = null;

            var createdTransaction = await _transactionRepository.AddAsync(transactionEntity);

            // Associate tags if provided
            if (createTransactionDto.TagIds?.Any() == true)
            {
                await _tagService.AssociateTagsWithTransactionAsync(createdTransaction.Id, createTransactionDto.TagIds);
            }

            return createdTransaction;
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

            // Validate tags if provided
            if (updateTransactionDto.TagIds?.Any() == true)
            {
                var validTags = await _tagService.GetTagsByIdsAsync(updateTransactionDto.TagIds, userId);
                if (validTags.Count() != updateTransactionDto.TagIds.Count)
                {
                    throw new ValidationException("One or more tags are invalid or do not exist");
                }
            }

            existingTransaction.Amount = updateTransactionDto.Amount;
            existingTransaction.Description = updateTransactionDto.Description;
            existingTransaction.TransactionDate = updateTransactionDto.TransactionDate.ToUniversalTime();
            existingTransaction.Category.Id = updateTransactionDto.CategoryId;
            existingTransaction.Notes = updateTransactionDto.Notes;
            existingTransaction.UpdatedAt = DateTimeOffset.UtcNow;

            // Update tag associations
            if (updateTransactionDto.TagIds != null)
            {
                if (updateTransactionDto.TagIds.Any())
                {
                    await _tagService.AssociateTagsWithTransactionAsync(id, updateTransactionDto.TagIds);
                }
                else
                {
                    await _tagService.RemoveTagsFromTransactionAsync(id);
                }
            }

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

        public async Task<DashboardAnalyticsDto> GetDashboardAnalyticsAsync(Guid userId, DateTime startDate, DateTime endDate)
        {
            // Convert DateTime to UTC DateTimeOffset to avoid PostgreSQL timezone issues
            var startDateOffset = new DateTimeOffset(startDate.Year, startDate.Month, startDate.Day, 0, 0, 0, TimeSpan.Zero);
            var endDateOffset = new DateTimeOffset(endDate.Year, endDate.Month, endDate.Day, 23, 59, 59, 999, TimeSpan.Zero);

            var query = _transactionRepository.GetQueryable()
                .Where(t => t.UserId == userId && t.TransactionDate >= startDateOffset && t.TransactionDate <= endDateOffset)
                .Include(t => t.Category);

            var transactions = await query.ToListAsync();

            var totalExpenses = transactions.Where(t => t.Type == Data.Enums.TransactionType.Expense)
                .Sum(t => t.Amount);
            var totalIncome = transactions.Where(t => t.Type == Data.Enums.TransactionType.Income)
                .Sum(t => t.Amount);

            // Get previous period for comparison
            var periodDays = (endDate - startDate).Days;
            var previousStart = startDate.AddDays(-periodDays);
            var previousEnd = startDate;

            // Convert previous period dates to UTC DateTimeOffset as well
            var previousStartOffset = new DateTimeOffset(previousStart.Year, previousStart.Month, previousStart.Day, 0, 0, 0, TimeSpan.Zero);
            var previousEndOffset = new DateTimeOffset(previousEnd.Year, previousEnd.Month, previousEnd.Day, 0, 0, 0, TimeSpan.Zero);

            var previousTransactions = await _transactionRepository.GetQueryable()
                .Where(t => t.UserId == userId && t.TransactionDate >= previousStartOffset && t.TransactionDate < previousEndOffset)
                .ToListAsync();

            var previousExpenses = previousTransactions.Where(t => t.Type == Data.Enums.TransactionType.Expense)
                .Sum(t => t.Amount);

            var percentageChange = previousExpenses > 0 
                ? ((totalExpenses - previousExpenses) / previousExpenses) * 100 
                : 0;

            // Monthly trends
            var monthlyTrends = transactions
                .GroupBy(t => new { t.TransactionDate.Year, t.TransactionDate.Month })
                .Select(g => new MonthlySummaryDto
                {
                    Year = g.Key.Year,
                    Month = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                    TotalExpenses = g.Where(t => t.Type == Data.Enums.TransactionType.Expense).Sum(t => t.Amount),
                    TotalIncome = g.Where(t => t.Type == Data.Enums.TransactionType.Income).Sum(t => t.Amount),
                    TransactionCount = g.Count()
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => DateTime.ParseExact(x.Month, "MMMM", CultureInfo.CurrentCulture).Month)
                .ToList();

            // Category breakdown
            var categoryBreakdown = transactions
                .Where(t => t.Type == Data.Enums.TransactionType.Expense)
                .GroupBy(t => new { t.Category.Id, t.Category.Name, t.Category.Color })
                .Select(g => new CategorySummaryDto
                {
                    CategoryId = g.Key.Id,
                    CategoryName = g.Key.Name,
                    CategoryColor = g.Key.Color,
                    TotalAmount = g.Sum(t => t.Amount),
                    TransactionCount = g.Count(),
                    Percentage = totalExpenses > 0 ? (g.Sum(t => t.Amount) / totalExpenses) * 100 : 0
                })
                .OrderByDescending(c => c.TotalAmount)
                .ToList();

            // Recent transactions (last 10)
            var recentTransactions = transactions
                .OrderByDescending(t => t.TransactionDate)
                .Take(10)
                .Select(t => _mapper.Map<TransactionDto>(t))
                .ToList();

            return new DashboardAnalyticsDto
            {
                TotalExpenses = totalExpenses,
                TotalIncome = totalIncome,
                NetIncome = totalIncome - totalExpenses,
                TransactionCount = transactions.Count,
                PercentageChange = percentageChange,
                Period = $"{startDate:MMM yyyy} - {endDate:MMM yyyy}",
                MonthlyTrends = monthlyTrends,
                CategoryBreakdown = categoryBreakdown,
                RecentTransactions = recentTransactions
            };
        }

        public async Task<string> ExportTransactionsToCsvAsync(TransactionFilterSpecification filter)
        {
            var query = _transactionRepository.GetQueryable();
            query = filter.ApplyTo(query);

            var transactions = await query
                .Include(t => t.Category)
                .OrderByDescending(t => t.TransactionDate)
                .ToListAsync();

            var csv = new StringBuilder();
            csv.AppendLine("Date,Description,Amount,Type,Category,Currency,Notes,Voice Generated");

            foreach (var transaction in transactions)
            {
                csv.AppendLine($"{transaction.TransactionDate:yyyy-MM-dd HH:mm:ss}," +
                             $"\"{transaction.Description}\"," +
                             $"{transaction.Amount}," +
                             $"{transaction.Type}," +
                             $"\"{transaction.Category?.Name ?? "Uncategorized"}\"," +
                             $"{transaction.Currency}," +
                             $"\"{transaction.Notes ?? ""}\"," +
                             $"{transaction.IsVoiceGenerated}");
            }

            return csv.ToString();
        }

        public async Task<byte[]> ExportTransactionsToExcelAsync(TransactionFilterSpecification filter)
        {
            // For now, return CSV as bytes - you can implement Excel generation later with a library like ClosedXML
            var csvContent = await ExportTransactionsToCsvAsync(filter);
            return Encoding.UTF8.GetBytes(csvContent);
        }
    }
}