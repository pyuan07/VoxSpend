using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data;

public static class SeedData
{
    /// <param name="demoPasswordHash">
    /// Hash of the demo password, created by the application's password service so the demo user can
    /// actually sign in (the Data layer cannot reference Core's hashing).
    /// </param>
    public static async Task SeedDemoDataAsync(AppDbContext context, string demoPasswordHash)
    {
        // Check if demo data already exists
        if (context.Users.Any(u => u.Email == "demo@voxspend.com"))
        {
            return; // Demo data already seeded
        }

        // Create demo user
        var demoUser = new User
        {
            Id = Guid.NewGuid(),
            Email = "demo@voxspend.com",
            Username = "demouser",
            PasswordHash = demoPasswordHash,
            IsEmailVerified = true,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-30),
            // The demo account comes with data, so it opens the dashboard rather than first-run onboarding
            OnboardingCompletedAt = DateTimeOffset.UtcNow.AddDays(-30)
        };

        context.Users.Add(demoUser);
        await context.SaveChangesAsync();

        // Create default account for demo user
        var defaultAccount = new Account
        {
            UserId = demoUser.Id,
            Name = "Main Account",
            Description = "Primary checking account",
            Type = AccountType.Checking,
            Balance = 5000.00m,
            Currency = CurrencyCode.USD,
            IsDefault = true,
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-30),
            UpdatedAt = DateTimeOffset.UtcNow.AddDays(-30)
        };

        context.Accounts.Add(defaultAccount);
        await context.SaveChangesAsync();

        // The demo uses the built-in categories (seeded by the migrations), like a new user's account does
        var categories = context.Categories.Where(c => c.UserId == null).ToList();

        // Create demo transactions over the past 30 days
        var random = new Random(12345); // Fixed seed for consistent demo data
        var transactions = new List<Transaction>();

        var transactionData = new[]
        {
            new { Amount = 12.50m, Description = "Lunch at Joe's Cafe", CategoryName = "Food & Dining", DaysAgo = 1, Type = TransactionType.Expense },
            new { Amount = 3.25m, Description = "Coffee and pastry", CategoryName = "Food & Dining", DaysAgo = 1, Type = TransactionType.Expense },
            new { Amount = 45.00m, Description = "Gas station fill-up", CategoryName = "Transportation", DaysAgo = 2, Type = TransactionType.Expense },
            new { Amount = 89.99m, Description = "Grocery shopping at SuperMart", CategoryName = "Food & Dining", DaysAgo = 3, Type = TransactionType.Expense },
            new { Amount = 15.00m, Description = "Movie ticket", CategoryName = "Entertainment", DaysAgo = 4, Type = TransactionType.Expense },
            new { Amount = 120.50m, Description = "Electric bill payment", CategoryName = "Utilities", DaysAgo = 5, Type = TransactionType.Expense },
            new { Amount = 67.25m, Description = "New running shoes", CategoryName = "Shopping", DaysAgo = 6, Type = TransactionType.Expense },
            new { Amount = 25.00m, Description = "Pharmacy prescription", CategoryName = "Health", DaysAgo = 7, Type = TransactionType.Expense },
            new { Amount = 2500.00m, Description = "Monthly salary deposit", CategoryName = "Salary", DaysAgo = 7, Type = TransactionType.Income },
            new { Amount = 18.75m, Description = "Dinner at Pizza Palace", CategoryName = "Food & Dining", DaysAgo = 8, Type = TransactionType.Expense },
            new { Amount = 8.50m, Description = "Bus fare for the week", CategoryName = "Transportation", DaysAgo = 9, Type = TransactionType.Expense },
            new { Amount = 95.00m, Description = "Internet bill", CategoryName = "Utilities", DaysAgo = 10, Type = TransactionType.Expense },
            new { Amount = 156.80m, Description = "Weekend shopping spree", CategoryName = "Shopping", DaysAgo = 12, Type = TransactionType.Expense },
            new { Amount = 75.00m, Description = "Concert tickets", CategoryName = "Entertainment", DaysAgo = 14, Type = TransactionType.Expense },
            new { Amount = 32.40m, Description = "Lunch with colleagues", CategoryName = "Food & Dining", DaysAgo = 15, Type = TransactionType.Expense },
            new { Amount = 450.00m, Description = "Flight booking for vacation", CategoryName = "Travel", DaysAgo = 16, Type = TransactionType.Expense },
            new { Amount = 28.90m, Description = "Taxi ride home", CategoryName = "Transportation", DaysAgo = 18, Type = TransactionType.Expense },
            new { Amount = 65.75m, Description = "Doctor visit copay", CategoryName = "Health", DaysAgo = 20, Type = TransactionType.Expense },
            new { Amount = 43.20m, Description = "Grocery run", CategoryName = "Food & Dining", DaysAgo = 22, Type = TransactionType.Expense },
            new { Amount = 200.00m, Description = "Freelance project payment", CategoryName = "Freelance", DaysAgo = 23, Type = TransactionType.Income },
            new { Amount = 89.50m, Description = "New jacket", CategoryName = "Shopping", DaysAgo = 25, Type = TransactionType.Expense },
            new { Amount = 22.30m, Description = "Coffee shop work session", CategoryName = "Food & Dining", DaysAgo = 27, Type = TransactionType.Expense },
            new { Amount = 180.00m, Description = "Phone bill", CategoryName = "Utilities", DaysAgo = 28, Type = TransactionType.Expense }
        };

        foreach (var item in transactionData)
        {
            var category = categories.First(c => c.Name == item.CategoryName);
            var transactionDate = DateTimeOffset.UtcNow.AddDays(-item.DaysAgo);

            // Amounts are always positive; Type says whether it is money in or out (as the API stores them)
            transactions.Add(new Transaction
            {
                UserId = demoUser.Id,
                Description = item.Description,
                Amount = item.Amount,
                Currency = CurrencyCode.USD,
                Type = item.Type,
                TransactionDate = transactionDate,
                CategoryId = category.Id,
                AccountId = defaultAccount.Id,
                CreatedAt = transactionDate.AddMinutes(random.Next(1, 60)),
                UpdatedAt = transactionDate.AddMinutes(random.Next(1, 60))
            });
        }

        context.Transactions.AddRange(transactions);
        // The account started at 5,000 a month ago; its balance includes the demo transactions, as the app's would
        defaultAccount.Balance += transactions.Sum(t => t.Type == TransactionType.Income ? t.Amount : -t.Amount);
        await context.SaveChangesAsync();

        // Create some recurring transactions
        var recurringTransactions = new[]
        {
            new RecurringTransaction
            {
                UserId = demoUser.Id,
                Name = "Gym Membership",
                Description = "Monthly gym membership payment",
                Amount = 85.00m,
                Currency = CurrencyCode.USD,
                Type = TransactionType.Expense,
                CategoryId = categories.First(c => c.Name == "Health").Id,
                AccountId = defaultAccount.Id,
                Pattern = RecurrencePattern.Monthly,
                StartDate = DateTimeOffset.UtcNow.AddDays(-30),
                NextExecutionDate = DateTimeOffset.UtcNow.AddDays(0), // Due today
                RequiresApproval = true,
                Status = RecurringTransactionStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-30),
                UpdatedAt = DateTimeOffset.UtcNow.AddDays(-30)
            },
            new RecurringTransaction
            {
                UserId = demoUser.Id,
                Name = "Rent Payment",
                Description = "Monthly rent payment",
                Amount = 1200.00m,
                Currency = CurrencyCode.USD,
                Type = TransactionType.Expense,
                CategoryId = categories.First(c => c.Name == "Utilities").Id,
                AccountId = defaultAccount.Id,
                Pattern = RecurrencePattern.Monthly,
                StartDate = DateTimeOffset.UtcNow.AddDays(-30),
                NextExecutionDate = DateTimeOffset.UtcNow.AddDays(7), // Due next week
                RequiresApproval = true,
                Status = RecurringTransactionStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-30),
                UpdatedAt = DateTimeOffset.UtcNow.AddDays(-30)
            },
            new RecurringTransaction
            {
                UserId = demoUser.Id,
                Name = "Salary",
                Description = "Monthly salary deposit",
                Amount = 2500.00m,
                Currency = CurrencyCode.USD,
                Type = TransactionType.Income,
                CategoryId = categories.First(c => c.Name == "Salary").Id,
                AccountId = defaultAccount.Id,
                Pattern = RecurrencePattern.Monthly,
                StartDate = DateTimeOffset.UtcNow.AddDays(-30),
                NextExecutionDate = DateTimeOffset.UtcNow.AddDays(23), // Due end of month
                RequiresApproval = false, // Income usually doesn't need approval
                Status = RecurringTransactionStatus.Active,
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-30),
                UpdatedAt = DateTimeOffset.UtcNow.AddDays(-30)
            }
        };

        context.RecurringTransactions.AddRange(recurringTransactions);
        await context.SaveChangesAsync();
    }
}