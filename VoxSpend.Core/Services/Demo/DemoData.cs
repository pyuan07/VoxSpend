using System.Globalization;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Core.Services.RecurringTransactions;
using VoxSpend.Data.Configurations;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Core.Services.Demo;

/// <summary>
/// The made-up records a demo visitor starts with: two months, so comparisons, budgets, the calendar and
/// reports all have something to show. Everything is in one currency, so no exchange rate is needed.
/// </summary>
public static class DemoData
{
    /// <summary>Roughly how many units buy what one US dollar does, so lunch doesn't cost 12.50 yen.</summary>
    private static readonly Dictionary<CurrencyCode, decimal> Scale = new()
    {
        [CurrencyCode.USD] = 1m,
        [CurrencyCode.SGD] = 1m,
        [CurrencyCode.MYR] = 1.5m,
        [CurrencyCode.CNY] = 4m,
        [CurrencyCode.TWD] = 20m,
        [CurrencyCode.JPY] = 100m,
    };

    private sealed record Item(int DaysAgo, string CategoryName, decimal Amount, string Description, bool OnCard);

    // Days ago | category | amount in US dollars | description | "card" if paid by credit card
    private const string ItemTable = """
        1 | Food & Dining | 12.50 | Noodle soup lunch
        1 | Transportation | 8 | Train tickets | card
        2 | Food & Dining | 4.80 | Morning coffee
        3 | Food & Dining | 64.30 | Weekly groceries | card
        4 | Entertainment | 15 | Movie ticket | card
        5 | Utilities | 82.40 | Electricity bill
        6 | Shopping | 69.90 | Running shoes | card
        8 | Food & Dining | 38.20 | Dinner with friends | card
        9 | Transportation | 45 | Petrol
        10 | Food & Dining | 58.75 | Weekly groceries | card
        12 | Health | 25 | Pharmacy
        13 | Salary | 3200 | Monthly salary
        14 | Housing | 950 | Rent
        15 | Utilities | 39 | Home internet
        17 | Food & Dining | 61.10 | Weekly groceries | card
        19 | Entertainment | 12 | Music subscription | card
        21 | Food & Dining | 22.60 | Lunch with colleagues
        23 | Travel | 180 | Weekend trip hotel | card
        25 | Transportation | 11.50 | Taxi to the airport | card
        27 | Food & Dining | 55.40 | Weekly groceries | card
        29 | Freelance | 400 | Logo design project
        32 | Food & Dining | 47.90 | Birthday dinner | card
        34 | Shopping | 120 | Winter jacket | card
        36 | Utilities | 78.10 | Electricity bill
        38 | Food & Dining | 66.20 | Weekly groceries | card
        40 | Transportation | 48 | Petrol
        43 | Salary | 3200 | Monthly salary
        44 | Housing | 950 | Rent
        45 | Utilities | 39 | Home internet
        47 | Food & Dining | 59.80 | Weekly groceries | card
        49 | Entertainment | 12 | Music subscription | card
        52 | Health | 60 | Dentist
        55 | Food & Dining | 72.50 | Weekly groceries | card
        58 | Shopping | 34.90 | Books | card
        """;

    private static readonly Item[] Items = [.. ItemTable.Split('\n').Select(ParseItem)];

    private static Item ParseItem(string line)
    {
        var cells = line.Split('|', StringSplitOptions.TrimEntries);
        return new Item(
            int.Parse(cells[0], CultureInfo.InvariantCulture), cells[1],
            decimal.Parse(cells[2], CultureInfo.InvariantCulture), cells[3], OnCard: cells.Length > 4);
    }

    /// <summary>The currency the demo uses for a visitor's own: theirs if amounts for it exist, else US dollars.</summary>
    public static CurrencyCode CurrencyFor(CurrencyCode requested) =>
        Scale.ContainsKey(requested) ? requested : CurrencyCode.USD;

    /// <summary>A new, unsaved demo user with accounts, transactions and budgets attached.</summary>
    /// <param name="language">App language code ("en", "cn", "tw"), also used to recognise speech</param>
    public static User CreateUser(CurrencyCode currency, string language, DateTimeOffset now)
    {
        currency = CurrencyFor(currency);
        var name = "demo-" + Guid.NewGuid().ToString("N");
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = name + DemoAccounts.EmailSuffix,
            Username = name[..13],
            PasswordHash = OAuthAccountResolver.CreateUnusablePasswordHash(),
            DefaultCurrency = currency,
            DefaultLanguage = language,
            VoiceLanguage = language,
            OnboardingCompletedAt = now,
            LastLogin = now,
            CreatedAt = now,
        };

        var bank = NewAccount(user, "Main Account", AccountType.Checking, 2500m, "wallet", "#6366f1");
        bank.IsDefault = true;
        var card = NewAccount(user, "Credit Card", AccountType.CreditCard, 0m, "credit-card", "#f97316");
        user.Accounts.Add(bank);
        user.Accounts.Add(card);

        foreach (var item in Items)
        {
            var category = FindCategory(item.CategoryName);
            var account = item.OnCard ? card : bank;
            var amount = Money(item.Amount, currency);
            user.Transactions.Add(new Transaction
            {
                UserId = user.Id,
                Account = account,
                CategoryId = category.Id,
                Type = category.Type,
                Description = item.Description,
                Amount = amount,
                Currency = currency,
                TransactionDate = now.AddDays(-item.DaysAgo),
            });
            account.Balance += category.Type == TransactionType.Income ? amount : -amount;
        }

        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var (categoryName, amount) in new[] { ("Food & Dining", 400m), ("Transportation", 120m), ("Shopping", 100m) })
        {
            user.Budgets.Add(new Budget
            {
                UserId = user.Id,
                CategoryId = FindCategory(categoryName).Id,
                Amount = Money(amount, currency),
                StartDate = monthStart,
                CreatedAt = now,
                UpdatedAt = now,
            });
        }

        return user;
    }

    /// <summary>Upcoming recurring items, for a user whose accounts are already saved.</summary>
    public static IReadOnlyList<RecurringTransaction> CreateRecurring(User user, DateTimeOffset now)
    {
        var bank = user.Accounts.Single(a => a.IsDefault);
        return
        [
            NewRecurring(user, bank, "Rent", "Housing", 950m, now.AddDays(-14), now),
            NewRecurring(user, bank, "Salary", "Salary", 3200m, now.AddDays(-13), now),
            NewRecurring(user, bank, "Home internet", "Utilities", 39m, now.AddDays(-15), now),
        ];
    }

    private static RecurringTransaction NewRecurring(
        User user, Account account, string name, string categoryName, decimal amount, DateTimeOffset start, DateTimeOffset now)
    {
        var category = FindCategory(categoryName);
        return new RecurringTransaction
        {
            UserId = user.Id,
            Name = name,
            Description = name,
            Amount = Money(amount, user.DefaultCurrency),
            Currency = user.DefaultCurrency,
            Type = category.Type,
            CategoryId = category.Id,
            AccountId = account.Id,
            Pattern = RecurrencePattern.Monthly,
            StartDate = start,
            NextExecutionDate = new RecurrenceSchedule(start, null, RecurrencePattern.Monthly, 1, TimeZoneInfo.Utc).NextAfter(now),
        };
    }

    private static Account NewAccount(User user, string name, AccountType type, decimal balance, string icon, string color) => new()
    {
        UserId = user.Id,
        Name = name,
        Type = type,
        Balance = Money(balance, user.DefaultCurrency),
        Currency = user.DefaultCurrency,
        Icon = icon,
        Color = color,
    };

    private static decimal Money(decimal usd, CurrencyCode currency)
    {
        var scale = Scale[currency];
        return Math.Round(usd * scale, scale >= 20 ? 0 : 2);
    }

    private static Category FindCategory(string name) => DefaultCategories.GetSeedData().First(c => c.Name == name);
}
