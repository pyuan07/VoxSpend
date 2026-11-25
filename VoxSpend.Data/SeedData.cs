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
            CreatedAt = DateTimeOffset.UtcNow.AddDays(-30)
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

        // Create demo categories
        var categories = new List<Category>
        {
            new() { Name = "Food & Dining", Description = "Restaurants, groceries, and food delivery", Icon = "🍽️", Color = "#FF6B6B", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Transportation", Description = "Car expenses, public transit, and ride sharing", Icon = "🚗", Color = "#4ECDC4", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Shopping", Description = "Clothing, electronics, and personal items", Icon = "🛍️", Color = "#45B7D1", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Entertainment", Description = "Movies, events, and leisure activities", Icon = "🎬", Color = "#96CEB4", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Bills & Utilities", Description = "Electricity, water, internet, and phone bills", Icon = "⚡", Color = "#FFEAA7", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Healthcare", Description = "Medical expenses, prescriptions, and health services", Icon = "🏥", Color = "#DDA0DD", UserId = demoUser.Id, Type = TransactionType.Expense },
            new() { Name = "Income", Description = "Salary, freelance, and other income sources", Icon = "💰", Color = "#98D8C8", UserId = demoUser.Id, Type = TransactionType.Income },
            new() { Name = "Travel", Description = "Vacation, business trips, and travel expenses", Icon = "✈️", Color = "#F7DC6F", UserId = demoUser.Id, Type = TransactionType.Expense }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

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
            new { Amount = 120.50m, Description = "Electric bill payment", CategoryName = "Bills & Utilities", DaysAgo = 5, Type = TransactionType.Expense },
            new { Amount = 67.25m, Description = "New running shoes", CategoryName = "Shopping", DaysAgo = 6, Type = TransactionType.Expense },
            new { Amount = 25.00m, Description = "Pharmacy prescription", CategoryName = "Healthcare", DaysAgo = 7, Type = TransactionType.Expense },
            new { Amount = 2500.00m, Description = "Monthly salary deposit", CategoryName = "Income", DaysAgo = 7, Type = TransactionType.Income },
            new { Amount = 18.75m, Description = "Dinner at Pizza Palace", CategoryName = "Food & Dining", DaysAgo = 8, Type = TransactionType.Expense },
            new { Amount = 8.50m, Description = "Bus fare for the week", CategoryName = "Transportation", DaysAgo = 9, Type = TransactionType.Expense },
            new { Amount = 95.00m, Description = "Internet bill", CategoryName = "Bills & Utilities", DaysAgo = 10, Type = TransactionType.Expense },
            new { Amount = 156.80m, Description = "Weekend shopping spree", CategoryName = "Shopping", DaysAgo = 12, Type = TransactionType.Expense },
            new { Amount = 75.00m, Description = "Concert tickets", CategoryName = "Entertainment", DaysAgo = 14, Type = TransactionType.Expense },
            new { Amount = 32.40m, Description = "Lunch with colleagues", CategoryName = "Food & Dining", DaysAgo = 15, Type = TransactionType.Expense },
            new { Amount = 450.00m, Description = "Flight booking for vacation", CategoryName = "Travel", DaysAgo = 16, Type = TransactionType.Expense },
            new { Amount = 28.90m, Description = "Taxi ride home", CategoryName = "Transportation", DaysAgo = 18, Type = TransactionType.Expense },
            new { Amount = 65.75m, Description = "Doctor visit copay", CategoryName = "Healthcare", DaysAgo = 20, Type = TransactionType.Expense },
            new { Amount = 43.20m, Description = "Grocery run", CategoryName = "Food & Dining", DaysAgo = 22, Type = TransactionType.Expense },
            new { Amount = 200.00m, Description = "Freelance project payment", CategoryName = "Income", DaysAgo = 23, Type = TransactionType.Income },
            new { Amount = 89.50m, Description = "New jacket", CategoryName = "Shopping", DaysAgo = 25, Type = TransactionType.Expense },
            new { Amount = 22.30m, Description = "Coffee shop work session", CategoryName = "Food & Dining", DaysAgo = 27, Type = TransactionType.Expense },
            new { Amount = 180.00m, Description = "Phone bill", CategoryName = "Bills & Utilities", DaysAgo = 28, Type = TransactionType.Expense }
        };

        foreach (var item in transactionData)
        {
            var category = categories.First(c => c.Name == item.CategoryName);
            var transactionDate = DateTimeOffset.UtcNow.AddDays(-item.DaysAgo);
            
            // For expenses, make amount negative; for income, keep positive
            var amount = item.Type == TransactionType.Expense ? -item.Amount : item.Amount;
            
            transactions.Add(new Transaction
            {
                UserId = demoUser.Id,
                Description = item.Description,
                Amount = amount,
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
        await context.SaveChangesAsync();

        // Create some recurring transactions
        var recurringTransactions = new[]
        {
            new RecurringTransaction
            {
                UserId = demoUser.Id,
                Name = "Gym Membership",
                Description = "Monthly gym membership payment",
                Amount = -85.00m,
                Currency = CurrencyCode.USD,
                Type = TransactionType.Expense,
                CategoryId = categories.First(c => c.Name == "Healthcare").Id,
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
                Amount = -1200.00m,
                Currency = CurrencyCode.USD,
                Type = TransactionType.Expense,
                CategoryId = categories.First(c => c.Name == "Bills & Utilities").Id,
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
                CategoryId = categories.First(c => c.Name == "Income").Id,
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