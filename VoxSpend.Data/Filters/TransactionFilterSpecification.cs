using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data.Filters
{
    public class TransactionFilterSpecification
    {
        public Guid UserId { get; private set; }
        public DateTimeOffset? StartDate { get; private set; }
        public DateTimeOffset? EndDate { get; private set; }
        public List<int> CategoryIds { get; private set; } = new List<int>();
        public TransactionType? Type { get; private set; }
        public int? AccountId { get; private set; }
        public int? TagId { get; private set; }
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

        public TransactionFilterSpecification WithCategories(IEnumerable<int>? categoryIds)
        {
            if (categoryIds != null && categoryIds.Any())
            {
                CategoryIds.AddRange(categoryIds);
            }
            return this;
        }

        public TransactionFilterSpecification WithType(TransactionType? type)
        {
            Type = type;
            return this;
        }

        public TransactionFilterSpecification WithAccount(int? accountId)
        {
            AccountId = accountId;
            return this;
        }

        public TransactionFilterSpecification WithTag(int? tagId)
        {
            TagId = tagId;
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

        public const int MaxPageSize = 200;

        public TransactionFilterSpecification WithPaging(int page, int pageSize)
        {
            Page = page > 0 ? page : 1;
            PageSize = pageSize > 0 ? Math.Min(pageSize, MaxPageSize) : 20;
            return this;
        }

        // Apply the specification to a query: filters, then sorting
        public IQueryable<Transaction> ApplyTo(IQueryable<Transaction> query)
        {
            query = ApplyFilters(query);
            return ApplyOrdering(query);
        }

        /// <summary>The user, date, category, type, account, tag and search filters only (no sorting or paging), e.g. for totals.</summary>
        public IQueryable<Transaction> ApplyFilters(IQueryable<Transaction> query)
        {
            // Base filter by user ID
            query = query.Where(e => e.UserId == UserId);

            // Date filtering
            if (StartDate.HasValue)
                query = query.Where(e => e.TransactionDate >= StartDate.Value);
            
            if (EndDate.HasValue)
                query = query.Where(e => e.TransactionDate <= EndDate.Value);

            // Category and search filters
            if (CategoryIds.Any())
                query = query.Where(e => CategoryIds.Contains(e.CategoryId));

            if (Type is TransactionType type)
                query = query.Where(e => e.Type == type);

            if (AccountId is int accountId)
                query = query.Where(e => e.AccountId == accountId);

            if (TagId is int tagId)
                query = query.Where(e => e.TransactionTags.Any(tt => tt.TagId == tagId));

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
    }
}
