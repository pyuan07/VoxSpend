using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using VoxSpend.Data.Configurations;
using VoxSpend.Data.Entities;

namespace VoxSpend.Data
{
    /// <summary>
    /// Application database context for Entity Framework Core
    /// </summary>
    public class AppDbContext : DbContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AppDbContext(DbContextOptions<AppDbContext> options, IHttpContextAccessor httpContextAccessor) : base(options)
        {
            _httpContextAccessor = httpContextAccessor;
		}

        public DbSet<User> Users { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Budget> Budgets { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<TransactionTag> TransactionTags { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<ExchangeRate> ExchangeRates { get; set; }
        public DbSet<RecurringTransaction> RecurringTransactions { get; set; }
        public DbSet<RecurringTransactionExecution> RecurringTransactionExecutions { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<UserExternalLogin> UserExternalLogins { get; set; }
        public DbSet<UserAiCredential> UserAiCredentials { get; set; }




        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var currentUserId = Guid.TryParse(_httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ? userId : Guid.Empty;
            var entries = ChangeTracker.Entries().Where(e => e.Entity is Transaction || e.Entity is User || e.Entity is Tag || e.Entity is TransactionTag || e.Entity is Account || e.Entity is ExchangeRate || e.Entity is RecurringTransaction || e.Entity is RecurringTransactionExecution);

            foreach (var entry in entries)
            {
                if (entry.Entity is Transaction transaction)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            transaction.CreatedAt = DateTimeOffset.UtcNow;
                            transaction.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            transaction.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(Transaction.CreatedAt)).IsModified = false;
                            break;
                    }
                }
                else if (entry.Entity is User user && entry.State == EntityState.Added)
                {
                    user.CreatedAt = DateTimeOffset.UtcNow;
                }
                else if (entry.Entity is Tag tag)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            tag.CreatedAt = DateTimeOffset.UtcNow;
                            tag.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            tag.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(Tag.CreatedAt)).IsModified = false;
                            break;
                    }
                }
                else if (entry.Entity is TransactionTag transactionTag && entry.State == EntityState.Added)
                {
                    transactionTag.CreatedAt = DateTimeOffset.UtcNow;
                }
                else if (entry.Entity is Account account)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            account.CreatedAt = DateTimeOffset.UtcNow;
                            account.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            account.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(Account.CreatedAt)).IsModified = false;
                            break;
                    }
                }
                else if (entry.Entity is ExchangeRate exchangeRate)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            exchangeRate.CreatedAt = DateTimeOffset.UtcNow;
                            exchangeRate.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            exchangeRate.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(ExchangeRate.CreatedAt)).IsModified = false;
                            break;
                    }
                }
                else if (entry.Entity is RecurringTransaction recurringTransaction)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            recurringTransaction.CreatedAt = DateTimeOffset.UtcNow;
                            recurringTransaction.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            recurringTransaction.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(RecurringTransaction.CreatedAt)).IsModified = false;
                            break;
                    }
                }
                else if (entry.Entity is RecurringTransactionExecution execution)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            execution.CreatedAt = DateTimeOffset.UtcNow;
                            execution.UpdatedAt = DateTimeOffset.UtcNow;
                            break;
                        case EntityState.Modified:
                            execution.UpdatedAt = DateTimeOffset.UtcNow;
                            entry.Property(nameof(RecurringTransactionExecution.CreatedAt)).IsModified = false;
                            break;
                    }
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Apply entity configurations
            modelBuilder.ApplyConfiguration(new CategoryConfiguration());
            modelBuilder.ApplyConfiguration(new TransactionConfiguration());
            modelBuilder.ApplyConfiguration(new UserConfiguration());
            modelBuilder.ApplyConfiguration(new BudgetConfiguration());
            modelBuilder.ApplyConfiguration(new TagConfiguration());
            modelBuilder.ApplyConfiguration(new TransactionTagConfiguration());
            modelBuilder.ApplyConfiguration(new AccountConfiguration());
            modelBuilder.ApplyConfiguration(new ExchangeRateConfiguration());
            modelBuilder.ApplyConfiguration(new RecurringTransactionConfiguration());
            modelBuilder.ApplyConfiguration(new RecurringTransactionExecutionConfiguration());
            modelBuilder.ApplyConfiguration(new RefreshTokenConfiguration());
            modelBuilder.ApplyConfiguration(new UserExternalLoginConfiguration());
            modelBuilder.ApplyConfiguration(new UserAiCredentialConfiguration());


        }
    }
} 