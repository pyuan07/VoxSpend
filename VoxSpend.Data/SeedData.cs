using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Data;

public static class SeedData
{
    public static async Task SeedDemoDataAsync(AppDbContext context)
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
            Name = "Demo User",
            CreatedAt = DateTime.UtcNow.AddDays(-30),
            UpdatedAt = DateTime.UtcNow.AddDays(-30)
        };

        context.Users.Add(demoUser);
        await context.SaveChangesAsync();

        // Create demo categories
        var categories = new List<Category>
        {
            new() { Id = Guid.NewGuid(), Name = "Food & Dining", Icon = "🍽️", Color = "#FF6B6B", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Transportation", Icon = "🚗", Color = "#4ECDC4", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Shopping", Icon = "🛍️", Color = "#45B7D1", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Entertainment", Icon = "🎬", Color = "#96CEB4", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Bills & Utilities", Icon = "⚡", Color = "#FFEAA7", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Healthcare", Icon = "🏥", Color = "#DDA0DD", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Income", Icon = "💰", Color = "#98D8C8", UserId = demoUser.Id },
            new() { Id = Guid.NewGuid(), Name = "Travel", Icon = "✈️", Color = "#F7DC6F", UserId = demoUser.Id }
        };

        context.Categories.AddRange(categories);
        await context.SaveChangesAsync();

        // Create demo transactions over the past 30 days
        var random = new Random(12345); // Fixed seed for consistent demo data
        var transactions = new List<Transaction>();

        var transactionData = new[]
        {
            (Amount: 12.50m, Description: "Lunch at Joe's Cafe", CategoryName: "Food & Dining", DaysAgo: 1),
            (Amount: 3.25m, Description: "Coffee and pastry", CategoryName: "Food & Dining", DaysAgo: 1),
            (Amount: 45.00m, Description: "Gas station fill-up", CategoryName: "Transportation", DaysAgo: 2),
            (Amount: 89.99m, Description: "Grocery shopping at SuperMart", CategoryName: "Food & Dining", DaysAgo: 3),
            (Amount: 15.00m, Description: "Movie ticket", CategoryName: "Entertainment", DaysAgo: 4),
            (Amount: 120.50m, Description: "Electric bill payment", CategoryName: "Bills & Utilities", DaysAgo: 5),
            (Amount: 67.25m, Description: "New running shoes", CategoryName: "Shopping", DaysAgo: 6),
            (Amount: 25.00m, Description: "Pharmacy prescription", CategoryName: "Healthcare", DaysAgo: 7),
            (Amount: 2500.00m, Description: "Monthly salary deposit", CategoryName: "Income", DaysAgo: 7, IsIncome: true),
            (Amount: 18.75m, Description: "Dinner at Pizza Palace", CategoryName: "Food & Dining", DaysAgo: 8),
            (Amount: 8.50m, Description: "Bus fare for the week", CategoryName: "Transportation", DaysAgo: 9),
            (Amount: 95.00m, Description: "Internet bill", CategoryName: "Bills & Utilities", DaysAgo: 10),
            (Amount: 156.80m, Description: "Weekend shopping spree", CategoryName: "Shopping", DaysAgo: 12),
            (Amount: 75.00m, Description: "Concert tickets", CategoryName: "Entertainment", DaysAgo: 14),
            (Amount: 32.40m, Description: "Lunch with colleagues", CategoryName: "Food & Dining", DaysAgo: 15),
            (Amount: 450.00m, Description: "Flight booking for vacation", CategoryName: "Travel", DaysAgo: 16),
            (Amount: 28.90m, Description: "Taxi ride home", CategoryName: "Transportation", DaysAgo: 18),
            (Amount: 65.75m, Description: "Doctor visit copay", CategoryName: "Healthcare", DaysAgo: 20),
            (Amount: 43.20m, Description: "Grocery run", CategoryName: "Food & Dining", DaysAgo: 22),
            (Amount: 200.00m, Description: "Freelance project payment", CategoryName: "Income", DaysAgo: 23, IsIncome: true),
            (Amount: 89.50m, Description: "New jacket", CategoryName: "Shopping", DaysAgo: 25),
            (Amount: 22.30m, Description: "Coffee shop work session", CategoryName: "Food & Dining", DaysAgo: 27),
            (Amount: 180.00m, Description: "Phone bill", CategoryName: "Bills & Utilities", DaysAgo: 28)
        };

        foreach (var (amount, description, categoryName, daysAgo, isIncome) in transactionData)
        {
            var category = categories.First(c => c.Name == categoryName);
            var transactionDate = DateTime.UtcNow.AddDays(-daysAgo);
            
            transactions.Add(new Transaction
            {
                Id = Guid.NewGuid(),
                Amount = isIncome ? amount : -amount,
                Description = description,
                Date = transactionDate,
                CategoryId = category.Id,
                UserId = demoUser.Id,
                CreatedAt = transactionDate.AddMinutes(random.Next(1, 60)),
                UpdatedAt = transactionDate.AddMinutes(random.Next(1, 60)),
                IsRecurring = false
            });
        }

        context.Transactions.AddRange(transactions);
        await context.SaveChangesAsync();

        // Create some recurring transactions
        var recurringTransactions = new[]
        {
            new RecurringTransaction
            {
                Id = Guid.NewGuid(),
                Amount = -85.00m,
                Description = "Monthly gym membership",
                CategoryId = categories.First(c => c.Name == "Healthcare").Id,
                UserId = demoUser.Id,
                RecurrenceType = RecurrenceType.Monthly,
                StartDate = DateTime.UtcNow.AddDays(-30),
                NextDueDate = DateTime.UtcNow.AddDays(0), // Due today
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                UpdatedAt = DateTime.UtcNow.AddDays(-30)
            },
            new RecurringTransaction
            {
                Id = Guid.NewGuid(),
                Amount = -1200.00m,
                Description = "Monthly rent payment",
                CategoryId = categories.First(c => c.Name == "Bills & Utilities").Id,
                UserId = demoUser.Id,
                RecurrenceType = RecurrenceType.Monthly,
                StartDate = DateTime.UtcNow.AddDays(-30),
                NextDueDate = DateTime.UtcNow.AddDays(7), // Due next week
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                UpdatedAt = DateTime.UtcNow.AddDays(-30)
            },
            new RecurringTransaction
            {
                Id = Guid.NewGuid(),
                Amount = 2500.00m,
                Description = "Monthly salary",
                CategoryId = categories.First(c => c.Name == "Income").Id,
                UserId = demoUser.Id,
                RecurrenceType = RecurrenceType.Monthly,
                StartDate = DateTime.UtcNow.AddDays(-30),
                NextDueDate = DateTime.UtcNow.AddDays(23), // Due end of month
                IsActive = true,
                CreatedAt = DateTime.UtcNow.AddDays(-30),
                UpdatedAt = DateTime.UtcNow.AddDays(-30)
            }
        };

        context.RecurringTransactions.AddRange(recurringTransactions);
        await context.SaveChangesAsync();
    }
}