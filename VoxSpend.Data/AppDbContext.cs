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




        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var currentUserId = Guid.TryParse(_httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var userId) ? userId : Guid.Empty;
            var entries = ChangeTracker.Entries().Where(e => e.Entity is Transaction || e.Entity is User);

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


        }
    }
} 