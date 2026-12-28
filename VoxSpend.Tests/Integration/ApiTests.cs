using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Integration;

/// <summary>
/// Calls the real API in-process (routing, model binding, authentication, middleware, controllers, services,
/// repositories) against a real PostgreSQL database, the way the SPA does: register, sign in, then use the
/// bearer token. Each test signs up its own user, so the tests don't depend on each other.
///
/// Skipped unless VOXSPEND_TEST_POSTGRES is set (see PostgresMoneyTests). Uses its own database, named after
/// the one in the connection string with an "_api" suffix, and drops it first.
/// </summary>
[TestFixture, Category("Postgres"), NonParallelizable]
public class ApiTests
{
    private const string Password = "Passw0rd!Passw0rd";
    private static readonly string? BaseConnectionString = Environment.GetEnvironmentVariable("VOXSPEND_TEST_POSTGRES");
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task StartApi()
    {
        if (string.IsNullOrEmpty(BaseConnectionString))
            Assert.Ignore("VOXSPEND_TEST_POSTGRES is not set");

        var builder = new NpgsqlConnectionStringBuilder(BaseConnectionString);
        builder.Database = (builder.Database ?? "voxspend") + "_api";
        var connectionString = builder.ConnectionString;
        await DropDatabaseAsync(builder);

        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
            host.UseSetting("JwtSettings:Secret", Convert.ToBase64String(Guid.NewGuid().ToByteArray().Concat(Guid.NewGuid().ToByteArray()).ToArray()));
            host.UseSetting("DatabaseSettings:AutoMigrate", "true");
            host.UseSetting("DatabaseSettings:SeedDemoData", "false");
            host.UseSetting("RateLimiting:General:Enabled", "false");
            host.UseSetting("FeatureFlags:EnableRecurringTransactions", "true");
            host.UseSetting("Sentry:Dsn", "");
            host.UseSetting("App:FrontendUrl", "https://localhost:5173");
            host.ConfigureServices(services =>
            {
                // No exchange-rate downloads or scheduled generation while the tests run.
                var background = services
                    .Where(d => d.ServiceType == typeof(IHostedService)
                                && (d.ImplementationType == typeof(ExchangeRateBackgroundService)
                                    || d.ImplementationType == typeof(RecurringTransactionBackgroundService)))
                    .ToList();
                foreach (var descriptor in background) services.Remove(descriptor);
            });
        });
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    [OneTimeTearDown]
    public void StopApi()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private static async Task DropDatabaseAsync(NpgsqlConnectionStringBuilder target)
    {
        var admin = new NpgsqlConnectionStringBuilder(target.ConnectionString) { Database = "postgres", Pooling = false };
        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{target.Database}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    // ---- helpers ----

    private sealed record Session(HttpClient Client, string Email);

    private async Task<Session> SignUpAsync()
    {
        var name = "u" + Guid.NewGuid().ToString("N")[..12];
        var email = name + "@example.com";
        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email, username = name, password = Password, confirmPassword = Password, defaultCurrency = "USD",
        });
        register.StatusCode.Should().Be(HttpStatusCode.OK, await register.Content.ReadAsStringAsync());

        var login = await _client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var token = (await ReadDataAsync(login)).GetProperty("token").GetString();

        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        client.DefaultRequestHeaders.Add("X-VoxSpend-Client", "web");
        return new Session(client, email);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(body);
        document.RootElement.GetProperty("success").GetBoolean().Should().BeTrue(body);
        return document.RootElement.GetProperty("data").Clone();
    }

    private static async Task<JsonElement> GetDataAsync(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"GET {url}: {await response.Content.ReadAsStringAsync()}");
        return await ReadDataAsync(response);
    }

    private static async Task<JsonElement> SendAsync(HttpClient client, HttpMethod method, string url, object? body = null,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body != null) request.Content = JsonContent.Create(body, options: Json);
        var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(expected, $"{method} {url}: {text}");
        return text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<int> DefaultAccountIdAsync(HttpClient client) =>
        (await GetDataAsync(client, "/api/accounts/default")).GetProperty("id").GetInt32();

    private static async Task<int> CategoryIdAsync(HttpClient client, int type)
    {
        var categories = await GetDataAsync(client, "/api/categories");
        return categories.EnumerateArray().First(c => c.GetProperty("type").GetInt32() == type).GetProperty("id").GetInt32();
    }

    private static async Task<decimal> BalanceAsync(HttpClient client, int accountId) =>
        (await GetDataAsync(client, $"/api/accounts/{accountId}")).GetProperty("balance").GetDecimal();

    private static object Expense(int accountId, int categoryId, decimal amount, string description = "Lunch") => new
    {
        description, amount, currency = "USD", type = 0, transactionDate = DateTimeOffset.UtcNow, categoryId, accountId,
    };

    // ---- tests ----

    [Test]
    public async Task Healthcheck_IsHealthy()
    {
        var response = await _client.GetAsync("/healthcheck");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<HttpClient> StartDemoAsync()
    {
        var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add("X-VoxSpend-Client", "web");
        var response = await client.PostAsJsonAsync("/api/auth/demo", new { currency = "MYR", language = "en" });
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var token = (await ReadDataAsync(response)).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Test]
    public async Task Demo_WithoutTheClientHeader_IsRefused()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/demo", new { currency = "USD" });
        response.IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task Demo_OpensAnAccountWithRecords_ThatSurvivesAReload()
    {
        var demo = await StartDemoAsync();

        var profile = await GetDataAsync(demo, "/api/user/profile");
        profile.GetProperty("isDemo").GetBoolean().Should().BeTrue();
        profile.GetProperty("onboardingCompleted").GetBoolean().Should().BeTrue();
        profile.GetProperty("hasPassword").GetBoolean().Should().BeFalse();
        (await GetDataAsync(demo, "/api/accounts")).GetArrayLength().Should().Be(2);
        (await GetDataAsync(demo, "/api/budgets")).GetArrayLength().Should().Be(3);
        (await demo.PostAsync("/api/auth/refresh-token", null)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await GetDataAsync((await SignUpAsync()).Client, "/api/user/profile")).GetProperty("isDemo").GetBoolean().Should().BeFalse();
    }

    [Test]
    public async Task Demo_Expired_IsDeletedWithEverythingItOwns_AndNothingElse()
    {
        var expired = await StartDemoAsync();
        var fresh = await StartDemoAsync();
        var real = await SignUpAsync();
        // Everything a visitor can add, including rows that block deleting the accounts and categories they use
        var category = (await SendAsync(expired, HttpMethod.Post, "/api/categories",
            new { name = "Demo own", description = "x", type = 1, icon = "utensils", color = "#FF5733" }, HttpStatusCode.Created)).GetProperty("data").GetProperty("id").GetInt32();
        await SendAsync(expired, HttpMethod.Post, "/api/tags", new { name = "trip", color = "#6B7280" }, HttpStatusCode.Created);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var expiredId = Guid.Parse((await GetDataAsync(expired, "/api/user/profile")).GetProperty("id").GetString()!);
        var realId = Guid.Parse((await GetDataAsync(real.Client, "/api/user/profile")).GetProperty("id").GetString()!);
        var freshId = Guid.Parse((await GetDataAsync(fresh, "/api/user/profile")).GetProperty("id").GetString()!);
        await db.Transactions.Where(t => t.UserId == expiredId).Take(1).ExecuteUpdateAsync(s => s.SetProperty(t => t.CategoryId, category));
        var tagId = await db.Tags.Where(t => t.UserId == expiredId).Select(t => t.Id).SingleAsync();
        var transactionId = await db.Transactions.Where(t => t.UserId == expiredId).Select(t => t.Id).FirstAsync();
        db.TransactionTags.Add(new TransactionTag { TagId = tagId, TransactionId = transactionId });
        await db.SaveChangesAsync();
        // The real user is as old as the expired demo: age alone must never delete anyone
        await db.Users.Where(u => u.Id == expiredId || u.Id == realId)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.CreatedAt, DateTimeOffset.UtcNow.AddHours(-25)));

        await StartDemoAsync();

        (await db.Users.CountAsync(u => u.Id == expiredId)).Should().Be(0);
        (await db.Transactions.CountAsync(t => t.UserId == expiredId)).Should().Be(0);
        (await db.RecurringTransactions.CountAsync(t => t.UserId == expiredId)).Should().Be(0);
        (await db.Accounts.CountAsync(a => a.UserId == expiredId)).Should().Be(0);
        (await db.Categories.CountAsync(c => c.UserId == expiredId)).Should().Be(0);
        (await db.RefreshTokens.CountAsync(r => r.UserId == expiredId)).Should().Be(0);
        (await db.Transactions.CountAsync(t => t.UserId == freshId)).Should().BeGreaterThan(30);
        (await db.Accounts.CountAsync(a => a.UserId == realId)).Should().Be(1);
        (await db.Categories.CountAsync(c => c.UserId == null)).Should().BeGreaterThan(10);
    }

    [Test]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/transactions");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task Login_WrongPassword_Returns401WithoutDetails()
    {
        var session = await SignUpAsync();
        var response = await _client.PostAsJsonAsync("/api/auth/login", new { email = session.Email, password = "Wrong-Passw0rd!" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await response.Content.ReadAsStringAsync()).Should().NotContain("Exception");
    }

    [Test]
    public async Task Register_DuplicateEmail_IsRejected()
    {
        var session = await SignUpAsync();
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            email = session.Email, username = "other" + Guid.NewGuid().ToString("N")[..8],
            password = Password, confirmPassword = Password, defaultCurrency = "USD",
        });

        ((int)response.StatusCode).Should().BeInRange(400, 409);
    }

    [Test]
    public async Task NewUser_HasProfileDefaultAccountAndPendingOnboarding()
    {
        var session = await SignUpAsync();

        var profile = await GetDataAsync(session.Client, "/api/user/profile");
        profile.GetProperty("email").GetString().Should().Be(session.Email);
        profile.GetProperty("onboardingCompleted").GetBoolean().Should().BeFalse();

        await SendAsync(session.Client, HttpMethod.Post, "/api/user/onboarding/complete");
        (await GetDataAsync(session.Client, "/api/user/profile")).GetProperty("onboardingCompleted").GetBoolean().Should().BeTrue();

        (await DefaultAccountIdAsync(session.Client)).Should().BePositive();
    }

    [Test]
    public async Task UpdatePreferences_SetsVoiceLanguageAndAutoClearsIt()
    {
        var session = await SignUpAsync();

        await SendAsync(session.Client, HttpMethod.Put, "/api/user/preferences",
            new { defaultCurrency = "USD", defaultLanguage = "en", voiceLanguage = "tw" });
        (await GetDataAsync(session.Client, "/api/user/profile")).GetProperty("voiceLanguage").GetString().Should().Be("tw");

        await SendAsync(session.Client, HttpMethod.Put, "/api/user/preferences",
            new { defaultCurrency = "USD", defaultLanguage = "en", voiceLanguage = "auto" });
        (await GetDataAsync(session.Client, "/api/user/profile")).GetProperty("voiceLanguage").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Test]
    public async Task TransactionLifecycle_MovesTheAccountBalance()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var accountId = await DefaultAccountIdAsync(client);
        var categoryId = await CategoryIdAsync(client, type: 0);
        var before = await BalanceAsync(client, accountId);

        var created = await SendAsync(client, HttpMethod.Post, "/api/transactions", Expense(accountId, categoryId, 12.50m), HttpStatusCode.Created);
        created.GetProperty("success").GetBoolean().Should().BeTrue();
        var id = created.GetProperty("data").GetProperty("id").GetInt64();
        created.GetProperty("data").GetProperty("transactionDate").GetDateTimeOffset().Year.Should().Be(DateTimeOffset.UtcNow.Year);
        (await BalanceAsync(client, accountId)).Should().Be(before - 12.50m);

        var fetched = await GetDataAsync(client, $"/api/transactions/{id}");
        fetched.GetProperty("description").GetString().Should().Be("Lunch");

        await SendAsync(client, HttpMethod.Put, $"/api/transactions/{id}", new
        {
            description = "Dinner", amount = 20m, currency = "USD", type = 0, transactionDate = DateTimeOffset.UtcNow, categoryId, accountId,
        });
        (await BalanceAsync(client, accountId)).Should().Be(before - 20m);
        (await GetDataAsync(client, $"/api/transactions/{id}")).GetProperty("description").GetString().Should().Be("Dinner");

        var list = await GetDataAsync(client, "/api/transactions");
        list.ToString().Should().Contain("Dinner");

        await SendAsync(client, HttpMethod.Delete, $"/api/transactions/{id}");
        (await BalanceAsync(client, accountId)).Should().Be(before);
        (await client.GetAsync($"/api/transactions/{id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task CreateTransaction_InvalidAmount_Returns400()
    {
        var session = await SignUpAsync();
        var accountId = await DefaultAccountIdAsync(session.Client);
        var categoryId = await CategoryIdAsync(session.Client, type: 0);

        await SendAsync(session.Client, HttpMethod.Post, "/api/transactions", Expense(accountId, categoryId, 0m),
            HttpStatusCode.BadRequest);
    }

    [Test]
    public async Task Transactions_AreInvisibleToOtherUsers()
    {
        var owner = await SignUpAsync();
        var other = await SignUpAsync();
        var accountId = await DefaultAccountIdAsync(owner.Client);
        var categoryId = await CategoryIdAsync(owner.Client, type: 0);
        var created = await SendAsync(owner.Client, HttpMethod.Post, "/api/transactions", Expense(accountId, categoryId, 5m), HttpStatusCode.Created);
        var id = created.GetProperty("data").GetProperty("id").GetInt64();

        (await other.Client.GetAsync($"/api/transactions/{id}")).IsSuccessStatusCode.Should().BeFalse();
        (await other.Client.GetAsync($"/api/accounts/{accountId}")).IsSuccessStatusCode.Should().BeFalse();
        (await other.Client.DeleteAsync($"/api/transactions/{id}")).IsSuccessStatusCode.Should().BeFalse();
        (await BalanceAsync(owner.Client, accountId)).Should().Be(-5m);
    }

    [Test]
    public async Task BatchCreate_SavesEveryTransaction_AndAnalyticsSeeThem()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var accountId = await DefaultAccountIdAsync(client);
        var expenseCategory = await CategoryIdAsync(client, type: 0);
        var incomeCategory = await CategoryIdAsync(client, type: 1);

        var batch = await SendAsync(client, HttpMethod.Post, "/api/transactions/batch", new object[]
        {
            Expense(accountId, expenseCategory, 10m, "Coffee"),
            Expense(accountId, expenseCategory, 30m, "Groceries"),
            new { description = "Salary", amount = 100m, currency = "USD", type = 1, transactionDate = DateTimeOffset.UtcNow, categoryId = incomeCategory, accountId },
        }, HttpStatusCode.Created);

        // The SPA reads the saved ids from data[] to highlight the new rows.
        batch.GetProperty("success").GetBoolean().Should().BeTrue();
        batch.GetProperty("data").EnumerateArray().Select(t => t.GetProperty("id").GetInt64()).Should().HaveCount(3).And.OnlyHaveUniqueItems();

        (await BalanceAsync(client, accountId)).Should().Be(60m);

        var now = DateTime.UtcNow;
        var dashboard = await GetDataAsync(client, $"/api/transactions/analytics/dashboard?year={now.Year}&month={now.Month}");
        dashboard.ToString().Should().Contain("40");

        var start = new DateTime(now.Year, now.Month, 1).ToString("yyyy-MM-dd");
        var end = new DateTime(now.Year, now.Month, 1).AddMonths(1).AddDays(-1).ToString("yyyy-MM-dd");
        var report = await GetDataAsync(client, $"/api/transactions/analytics/report?startDate={start}&endDate={end}");
        report.ToString().Should().Contain("100");

        var csv = await client.GetAsync("/api/transactions/export/csv");
        csv.StatusCode.Should().Be(HttpStatusCode.OK);
        (await csv.Content.ReadAsStringAsync()).Should().Contain("Groceries");
    }

    [Test]
    public async Task Accounts_CreateUpdateAndTransfer()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var from = await DefaultAccountIdAsync(client);
        await SendAsync(client, HttpMethod.Put, $"/api/accounts/{from}/balance", new { balance = 100m });

        var created = await SendAsync(client, HttpMethod.Post, "/api/accounts", new
        {
            name = "Savings", type = 1, balance = 0m, currency = "USD",
        });
        var to = created.GetProperty("data").GetProperty("id").GetInt32();

        await SendAsync(client, HttpMethod.Put, $"/api/accounts/{to}", new { name = "Rainy day", type = 1, balance = 0m, currency = "USD", icon = "wallet", color = "#6366f1", isActive = true });
        (await GetDataAsync(client, $"/api/accounts/{to}")).GetProperty("name").GetString().Should().Be("Rainy day");

        await SendAsync(client, HttpMethod.Post, "/api/transfer/execute", new { fromAccountId = from, toAccountId = to, amount = 40m, description = "Save" });
        (await BalanceAsync(client, from)).Should().Be(60m);
        (await BalanceAsync(client, to)).Should().Be(40m);

        var accounts = await GetDataAsync(client, "/api/accounts");
        accounts.GetArrayLength().Should().Be(2);
        (await GetDataAsync(client, "/api/transfer/history")).ToString().Should().Contain("Save");
    }

    [Test]
    public async Task Transfer_MoreThanTheBalance_IsRejectedAndMovesNothing()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var from = await DefaultAccountIdAsync(client);
        var created = await SendAsync(client, HttpMethod.Post, "/api/accounts", new { name = "Savings", type = 1, balance = 0m, currency = "USD" });
        var to = created.GetProperty("data").GetProperty("id").GetInt32();

        var response = await client.PostAsJsonAsync("/api/transfer/execute", new { fromAccountId = from, toAccountId = to, amount = 50m });

        response.IsSuccessStatusCode.Should().BeFalse();
        (await BalanceAsync(client, from)).Should().Be(0m);
        (await BalanceAsync(client, to)).Should().Be(0m);
    }

    [Test]
    public async Task Categories_CreateRenameAndDelete()
    {
        var session = await SignUpAsync();
        var client = session.Client;

        var created = await SendAsync(client, HttpMethod.Post, "/api/categories", new
        {
            name = "Pets", description = "Food and vet", icon = "dog", color = "#f97316", type = 0,
        }, HttpStatusCode.Created);
        var id = created.GetProperty("data").GetProperty("id").GetInt32();

        await SendAsync(client, HttpMethod.Put, $"/api/categories/{id}", new
        {
            id, name = "Pet care", description = "Food and vet", icon = "dog", color = "#f97316", type = 0,
        });
        (await GetDataAsync(client, $"/api/categories/{id}")).GetProperty("name").GetString().Should().Be("Pet care");

        await SendAsync(client, HttpMethod.Delete, $"/api/categories/{id}");
        (await client.GetAsync($"/api/categories/{id}")).IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task BuiltInCategory_CannotBeChanged()
    {
        var session = await SignUpAsync();
        var builtIn = (await GetDataAsync(session.Client, "/api/categories")).EnumerateArray()
            .First(c => c.GetProperty("isSystem").GetBoolean());
        var id = builtIn.GetProperty("id").GetInt32();

        var response = await session.Client.DeleteAsync($"/api/categories/{id}");

        response.IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task Tags_AndBudgets_RoundTrip()
    {
        var session = await SignUpAsync();
        var client = session.Client;

        var tag = await SendAsync(client, HttpMethod.Post, "/api/tags", new { name = "work", color = "#6B7280" }, HttpStatusCode.Created);
        tag.GetProperty("data").GetProperty("name").GetString().Should().Be("work");
        var tagId = tag.GetProperty("data").GetProperty("id").GetInt32();
        (await GetDataAsync(client, "/api/tags")).ToString().Should().Contain("work");
        await SendAsync(client, HttpMethod.Delete, $"/api/tags/{tagId}");

        var categoryId = await CategoryIdAsync(client, type: 0);
        var budget = await SendAsync(client, HttpMethod.Post, "/api/budgets", new { categoryId, amount = 200m });
        var budgetId = budget.GetProperty("data").GetProperty("id").GetInt32();
        await SendAsync(client, HttpMethod.Put, $"/api/budgets/{budgetId}", new { categoryId, amount = 250m });
        (await GetDataAsync(client, $"/api/budgets/{budgetId}")).GetProperty("amount").GetDecimal().Should().Be(250m);
        (await client.GetAsync("/api/budgets/status")).StatusCode.Should().Be(HttpStatusCode.OK);
        await SendAsync(client, HttpMethod.Delete, $"/api/budgets/{budgetId}");
    }

    [Test]
    public async Task ChangePassword_ThenOldPasswordNoLongerWorks()
    {
        var session = await SignUpAsync();
        const string newPassword = "N3w-Passw0rd!Passw0rd";

        await SendAsync(session.Client, HttpMethod.Post, "/api/auth/change-password",
            new { currentPassword = Password, newPassword, confirmPassword = newPassword });

        (await _client.PostAsJsonAsync("/api/auth/login", new { email = session.Email, password = Password }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _client.PostAsJsonAsync("/api/auth/login", new { email = session.Email, password = newPassword }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    public async Task RefreshToken_WithoutClientHeader_IsRefused()
    {
        var response = await _client.PostAsync("/api/auth/refresh-token", null);

        response.IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task ReferenceEndpoints_Respond()
    {
        var session = await SignUpAsync();
        var client = session.Client;

        foreach (var url in new[]
                 {
                     "/api/currency/supported", "/api/user/ai", "/api/voice/services",
                     "/api/voice/ai-providers", "/api/recurring-transactions", "/api/transactions/currency-review",
                     "/api/auth/validate-token",
                 })
        {
            var response = await client.GetAsync(url);
            response.StatusCode.Should().Be(HttpStatusCode.OK, url);
        }
    }

    [Test]
    public async Task RecurringRule_CreatePauseResumeAndDelete()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var accountId = await DefaultAccountIdAsync(client);
        var categoryId = await CategoryIdAsync(client, type: 0);

        var created = await SendAsync(client, HttpMethod.Post, "/api/recurring-transactions", new
        {
            name = "Rent", amount = 900m, currency = "USD", type = 0, categoryId, accountId,
            pattern = 30, recurrenceInterval = 1, startDate = DateTimeOffset.UtcNow.AddDays(3), timeZoneId = "UTC",
        }, HttpStatusCode.Created);
        var id = created.GetProperty("data").GetProperty("id").GetInt64();

        (await GetDataAsync(client, "/api/recurring-transactions")).ToString().Should().Contain("Rent");
        await SendAsync(client, HttpMethod.Post, $"/api/recurring-transactions/{id}/pause");
        (await GetDataAsync(client, $"/api/recurring-transactions/{id}")).GetProperty("status").GetString().Should().Be(nameof(RecurringTransactionStatus.Paused));
        await SendAsync(client, HttpMethod.Post, $"/api/recurring-transactions/{id}/resume");
        (await GetDataAsync(client, $"/api/recurring-transactions/{id}")).GetProperty("status").GetString().Should().Be(nameof(RecurringTransactionStatus.Active));
        (await client.GetAsync($"/api/recurring-transactions/{id}/executions")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.GetAsync("/api/recurring-transactions/pending-approval")).StatusCode.Should().Be(HttpStatusCode.OK);

        await SendAsync(client, HttpMethod.Delete, $"/api/recurring-transactions/{id}");
        (await client.GetAsync($"/api/recurring-transactions/{id}")).IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task DeleteAccount_MovesItsBalanceIntoTheChosenAccount()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var keep = await DefaultAccountIdAsync(client);
        var created = await SendAsync(client, HttpMethod.Post, "/api/accounts", new { name = "Old card", type = 1, balance = 0m, currency = "USD" });
        var old = created.GetProperty("data").GetProperty("id").GetInt32();
        await SendAsync(client, HttpMethod.Put, $"/api/accounts/{old}/balance", new { balance = 25m });

        await SendAsync(client, HttpMethod.Delete, $"/api/accounts/{old}/delete-with-transfer?transferToAccountId={keep}");

        (await BalanceAsync(client, keep)).Should().Be(25m);
        (await GetDataAsync(client, "/api/accounts")).EnumerateArray()
            .Select(a => a.GetProperty("id").GetInt32()).Should().NotContain(old);
    }

    [Test]
    public async Task DeleteUsedCategory_NeedsMoveTo_AndMovesItsTransactions()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var accountId = await DefaultAccountIdAsync(client);
        var target = await CategoryIdAsync(client, type: 0);
        var created = await SendAsync(client, HttpMethod.Post, "/api/categories", new
        {
            name = "Hobbies", description = "Games and books", icon = "gamepad-2", color = "#22c55e", type = 0,
        }, HttpStatusCode.Created);
        var category = created.GetProperty("data").GetProperty("id").GetInt32();
        var transaction = await SendAsync(client, HttpMethod.Post, "/api/transactions", Expense(accountId, category, 8m, "Book"), HttpStatusCode.Created);
        var transactionId = transaction.GetProperty("data").GetProperty("id").GetInt64();

        (await client.DeleteAsync($"/api/categories/{category}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await SendAsync(client, HttpMethod.Delete, $"/api/categories/{category}?moveTo={target}");
        (await GetDataAsync(client, $"/api/transactions/{transactionId}")).GetProperty("categoryId").GetInt32().Should().Be(target);
    }

    [Test]
    public async Task Summaries_AndCsvExport_Respond()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var accountId = await DefaultAccountIdAsync(client);
        var categoryId = await CategoryIdAsync(client, type: 0);
        await SendAsync(client, HttpMethod.Post, "/api/transactions", Expense(accountId, categoryId, 7m), HttpStatusCode.Created);
        var now = DateTime.UtcNow;

        foreach (var url in new[]
                 {
                     "/api/transactions/totals", "/api/transactions/summary",
                     $"/api/transactions/analytics/monthly?year={now.Year}&month={now.Month}", $"/api/accounts/{accountId}/stats",
                     "/api/accounts/type/0", "/api/tags/suggestions?query=wo",
                 })
        {
            var response = await client.GetAsync(url);
            response.StatusCode.Should().Be(HttpStatusCode.OK, url);
        }

        var csv = await client.GetAsync("/api/transactions/export/csv");
        csv.StatusCode.Should().Be(HttpStatusCode.OK);
        (await csv.Content.ReadAsStringAsync()).Should().Contain("Description");
    }

    [Test]
    public async Task SetDefaultAccount_MovesTheDefault()
    {
        var session = await SignUpAsync();
        var client = session.Client;
        var created = await SendAsync(client, HttpMethod.Post, "/api/accounts", new { name = "Savings", type = 1, balance = 0m, currency = "USD" });
        var savings = created.GetProperty("data").GetProperty("id").GetInt32();

        await SendAsync(client, HttpMethod.Put, $"/api/accounts/{savings}/set-default");

        (await DefaultAccountIdAsync(client)).Should().Be(savings);
    }

    [Test]
    public async Task UnknownIds_Return404()
    {
        var session = await SignUpAsync();
        var client = session.Client;

        foreach (var url in new[] { "/api/transactions/999999", "/api/tags/999999", "/api/budgets/999999", "/api/categories/999999" })
        {
            var response = await client.GetAsync(url);
            response.StatusCode.Should().Be(HttpStatusCode.NotFound, url);
        }
    }
}
