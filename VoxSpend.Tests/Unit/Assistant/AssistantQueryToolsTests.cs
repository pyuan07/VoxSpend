using System.Text.Json;
using FluentAssertions;
using VoxSpend.Core.Services.Assistant;

namespace VoxSpend.Tests.Unit.Assistant;

[TestFixture]
public class AssistantQueryToolsTests : AssistantTestData
{
    private const string November = """{"from": "2026-11-01", "to": "2026-11-30"}""";

    private Task<AssistantTable> Run(string tool, string args) =>
        Tools.RunAsync(tool, JsonDocument.Parse(args).RootElement, AliceContext, CancellationToken.None);

    [Test]
    public async Task GetTotals_counts_only_the_callers_expenses_and_income_in_their_time_zone()
    {
        var table = await Run("get_totals", November);

        var row = table.Rows.Single();
        // 50 + 30 + 40 (10 USD) + 5 (31 Oct 20:00 UTC = 1 Nov in UTC+8); the transfer and Bob's rows are left out
        row["expenses"].Should().Be(125m);
        row["income"].Should().Be(1000m);
        row["net"].Should().Be(875m);
        row["count"].Should().Be(5);
        table.Currency.Should().Be("MYR");
    }

    [Test]
    public async Task SpendingByCategory_groups_converted_amounts_and_suggests_a_bar_chart()
    {
        var table = await Run("spending_by_category", November);

        table.Rows.Select(r => (r["category"], r["amount"])).Should().Equal(("Food", 95m), ("Transport", 30m));
        table.Rows[0]["share"].Should().Be(76m);
        table.Summary!["total"].Should().Be(125m);
        table.SuggestedChart.Should().Be(new AssistantChart(AssistantChart.Bar, "category", "amount"));
    }

    [Test]
    public async Task SpendingByAccount_lists_only_the_callers_accounts()
    {
        var table = await Run("spending_by_account", November);

        table.Rows.Select(r => r["account"]).Should().BeEquivalentTo(new[] { "Alice Wallet", "Alice Card" });
    }

    [Test]
    public async Task ComparePeriods_reports_both_totals_and_the_change()
    {
        var table = await Run("compare_periods",
            """{"from": "2026-11-01", "to": "2026-11-30", "compareFrom": "2026-10-01", "compareTo": "2026-10-31"}""");

        table.Rows.Select(r => r["amount"]).Should().Equal(125m, 70m);
        table.Summary!["change"].Should().Be(55m);
        table.Summary["changePercent"].Should().Be(78.6m);
    }

    [Test]
    public async Task TopTransactions_returns_the_largest_first()
    {
        var table = await Run("top_transactions", """{"from": "2026-11-01", "to": "2026-11-30", "limit": 2}""");

        table.Rows.Select(r => r["amount"]).Should().Equal(50m, 40m);
    }

    [Test]
    public async Task ListTransactions_never_returns_another_users_rows_even_when_the_text_matches_them()
    {
        var table = await Run("list_transactions", """{"from": "2026-01-01", "to": "2026-12-31", "text": "Bob"}""");

        table.Rows.Should().BeEmpty();
        table.Summary!["matched"].Should().Be(0);
    }

    [Test]
    public async Task ListTransactions_filters_by_text_and_category()
    {
        var table = await Run("list_transactions",
            """{"from": "2026-11-01", "to": "2026-11-30", "text": "coffee", "category": "food"}""");

        table.Rows.Should().ContainSingle().Which["amount"].Should().Be(40m);
    }

    [Test]
    public async Task Tools_return_nothing_for_a_user_with_no_data()
    {
        var stranger = AliceContext with { UserId = Guid.NewGuid() };

        var table = await Tools.RunAsync("get_totals", JsonDocument.Parse(November).RootElement, stranger, CancellationToken.None);

        table.Rows.Single()["count"].Should().Be(0);
    }

    [Test]
    public async Task Unknown_tool_is_rejected()
    {
        var act = () => Run("delete_all", "{}");

        await act.Should().ThrowAsync<AssistantToolException>().WithMessage("Unknown tool*");
    }

    [TestCase("[]", "args must be a JSON object*")]
    [TestCase("""{"to": "2026-11-30"}""", "from is required*")]
    [TestCase("""{"from": "01/11/2026", "to": "2026-11-30"}""", "from must be a date in yyyy-MM-dd format*")]
    [TestCase("""{"from": "2026-11-30", "to": "2026-11-01"}""", "to must not be before from*")]
    [TestCase("""{"from": "2020-01-01", "to": "2026-11-30"}""", "The date range may cover at most*")]
    [TestCase("""{"from": "2026-11-01", "to": "2026-11-30", "userId": "bbbbbbbb-0000-0000-0000-000000000002"}""", "Unknown argument. Allowed: from, to,*")]
    [TestCase("""{"from": "9999-12-31", "to": "9999-12-31"}""", "from must be between 1900 and 2200*")]
    [TestCase("""{"from": "2026-11-01", "to": "2026-11-30", "limit": 51}""", "limit must be between 1 and 50*")]
    [TestCase("""{"from": "2026-11-01", "to": "2026-11-30", "limit": "10"}""", "limit must be a whole number*")]
    [TestCase("""{"from": "2026-11-01", "to": "2026-11-30", "type": "transfer"}""", "type must be \"expense\" or \"income\"*")]
    [TestCase("""{"from": "2026-11-01", "to": "2026-11-30", "text": 42}""", "text must be a string*")]
    public async Task Invalid_arguments_are_rejected(string args, string expectedMessage)
    {
        var act = () => Run("list_transactions", args);

        await act.Should().ThrowAsync<AssistantToolException>().WithMessage(expectedMessage);
    }

    [Test]
    public async Task A_range_with_more_rows_than_one_load_may_read_is_refused_rather_than_summed_partially()
    {
        var category = Db.Categories.First(c => c.Id == 1001);
        var account = Db.Accounts.First(a => a.Id == 2001);
        Db.Transactions.AddRange(Enumerable.Range(0, AssistantQueryTools.MaxRowsPerLoad).Select(i => new VoxSpend.Data.Entities.Transaction
        {
            UserId = Alice, Amount = 1m, Currency = VoxSpend.Data.Enums.CurrencyCode.MYR, Description = $"Bulk {i}",
            Type = VoxSpend.Data.Enums.TransactionType.Expense, CategoryId = category.Id, Category = category,
            AccountId = account.Id, Account = account,
            TransactionDate = new DateTimeOffset(2026, 11, 15, 4, 0, 0, TimeSpan.Zero),
        }));
        await Db.SaveChangesAsync();

        var act = () => Run("get_totals", November);

        await act.Should().ThrowAsync<AssistantToolException>().WithMessage("*shorter date range*");
    }
}
