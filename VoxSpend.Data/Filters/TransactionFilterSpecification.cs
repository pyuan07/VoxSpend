using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data.Filters
{
    public class TransactionFilterSpecification
    {
        public Guid UserId { get; private set; }
        public DateTimeOffset? StartDate { get; private set; }
        public DateTimeOffset? EndDate { get; private set; }
        public List<int> CategoryIds { get; private set; } = new List<int>();
        public string? SearchTerm { get; private set; }
        public string SortBy { get; private set; } = "Date";
        public bool SortDescending { get; private set; } = true;
        public int Page { get; private set; } = 1;
        public int PageSize { get; private set; } = 20;


        public TransactionFilterSpecification(Guid userId)
        {
            UserId = userId;
        }

        // Builder methods
        public TransactionFilterSpecification WithDateRange(DateTime? start, DateTime? end)
        {
            // If start date is provided, convert it to UTC DateTimeOffset at start of day
            if (start.HasValue)
            {
                StartDate = new DateTimeOffset(start.Value.Year, start.Value.Month, start.Value.Day,
                    0, 0, 0, TimeSpan.Zero); // UTC start of day
            }

            // If end date is provided, convert it to UTC DateTimeOffset at end of day
            if (end.HasValue)
            {
                EndDate = new DateTimeOffset(end.Value.Year, end.Value.Month, end.Value.Day,
                    23, 59, 59, 999, TimeSpan.Zero); // UTC end of day
            }

            return this;
        }

        public TransactionFilterSpecification WithCategory(int? categoryId)
        {
            if (categoryId.HasValue)
            {
                CategoryIds.Add(categoryId.Value);
            }
            return this;
        }

        public TransactionFilterSpecification WithCategories(IEnumerable<int>? categoryIds)
        {
            if (categoryIds != null && categoryIds.Any())
            {
                CategoryIds.AddRange(categoryIds);
            }
            return this;
        }

        public TransactionFilterSpecification WithSearchTerm(string? searchTerm)
        {
            SearchTerm = searchTerm;
            return this;
        }

        public TransactionFilterSpecification WithSorting(string sortBy, bool descending = true)
        {
            SortBy = sortBy;
            SortDescending = descending;
            return this;
        }

        public TransactionFilterSpecification WithPaging(int page, int pageSize)
        {
            Page = page > 0 ? page : 1;
            PageSize = pageSize > 0 ? pageSize : 20;
            return this;
        }

        // Apply the specification to a query: filters, then sorting
        public IQueryable<Transaction> ApplyTo(IQueryable<Transaction> query)
        {
            query = ApplyFilters(query);
            return ApplyOrdering(query);
        }

        /// <summary>The user, date, category and search filters only (no sorting or paging), e.g. for totals.</summary>
        public IQueryable<Transaction> ApplyFilters(IQueryable<Transaction> query)
        {
            // Base filter by user ID
            query = query.Where(e => e.UserId == UserId);

            // Date filtering
            if (StartDate.HasValue)
                query = query.Where(e => e.TransactionDate >= StartDate.Value);
            
            if (EndDate.HasValue)
                query = query.Where(e => e.TransactionDate <= EndDate.Value);

            // Other simple filters that SQLite can handle
            if (CategoryIds.Any())
                query = query.Where(e => CategoryIds.Contains(e.CategoryId));

            if (!string.IsNullOrWhiteSpace(SearchTerm))
                query = query.Where(e =>
                    e.Description.ToLower().Contains(SearchTerm.ToLower()) ||
                    e.Notes != null && e.Notes.ToLower().Contains(SearchTerm.ToLower()));

            return query;
        }

        private IQueryable<Transaction> ApplyOrdering(IQueryable<Transaction> query)
        {
            // Apply sorting in SQL for all supported cases
            var sortByLower = SortBy?.ToLower();
            switch (sortByLower)
            {
                case "amount":
                    query = SortDescending
                        ? query.OrderByDescending(e => e.Amount).ThenByDescending(e => e.Id)
                        : query.OrderBy(e => e.Amount).ThenByDescending(e => e.Id);
                    break;
                    
                case "category":
                    query = SortDescending
                        ? query.OrderByDescending(e => e.Category.Name).ThenByDescending(e => e.TransactionDate).ThenByDescending(e => e.Id)
                        : query.OrderBy(e => e.Category.Name).ThenByDescending(e => e.TransactionDate).ThenByDescending(e => e.Id);
                    break;
                    
                case "date":
                case "transactiondate":
                default:
                    query = SortDescending
                        ? query.OrderByDescending(e => e.TransactionDate).ThenByDescending(e => e.Id)
                        : query.OrderBy(e => e.TransactionDate).ThenByDescending(e => e.Id);
                    break;
            }

            return query;
        }

        // Method to apply date filtering in memory after ToList() is called
        public List<Transaction> ApplyDateFiltering(List<Transaction> transactions)
        {
            if (StartDate.HasValue)
            {
                transactions = transactions.Where(t => t.TransactionDate >= StartDate.Value).ToList();
            }

            if (EndDate.HasValue)
            {
                transactions = transactions.Where(t => t.TransactionDate <= EndDate.Value).ToList();
            }

            return transactions;
        }

        // Add a separate method to sort the materialized list
        public List<Transaction> ApplySortingInMemory(List<Transaction> Transactions)
        {
            var sortByLower = SortBy?.ToLower();

            switch (sortByLower)
            {
                case "date":
                case "transactiondate":
                    return SortDescending
                        ? Transactions.OrderByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id) // Newest transactions first within same date
                                      .ToList()
                        : Transactions.OrderBy(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id) // Still newest transactions first within same date
                                      .ToList();

                case "amount":
                    return SortDescending
                        ? Transactions.OrderByDescending(e => e.Amount)
                                      .ThenByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id)
                                      .ToList()
                        : Transactions.OrderBy(e => e.Amount)
                                      .ThenByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id)
                                      .ToList();

                case "category":
                    return SortDescending
                        ? Transactions.OrderByDescending(e => e.Category.Name)
                                      .ThenByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id)
                                      .ToList()
                        : Transactions.OrderBy(e => e.Category.Name)
                                      .ThenByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id)
                                      .ToList();

                default:
                    return SortDescending
                        ? Transactions.OrderByDescending(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id) // Newest transactions first within same date
                                      .ToList()
                        : Transactions.OrderBy(e => e.TransactionDate)
                                      .ThenByDescending(e => e.Id) // Still newest transactions first within same date
                                      .ToList();
            }
        }

        private IQueryable<Transaction> ApplySorting(IQueryable<Transaction> query)
        {
            // This method is now deprecated, but kept for backward compatibility
            var sortByLower = SortBy?.ToLower();

            switch (sortByLower)
            {
                case "amount":
                    return SortDescending
                        ? query.OrderByDescending(e => e.Amount)
                        : query.OrderBy(e => e.Amount);

                case "category":
                    return SortDescending
                        ? query.OrderByDescending(e => e.Category.Name)
                        : query.OrderBy(e => e.Category.Name);

                default:
                    // No sorting here - we'll sort in memory
                    return query;
            }
        }
    }
}
