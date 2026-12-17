using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Enums;
using VoxSpend.Data.Interfaces.Repositories;
using Kind = VoxSpend.Core.Services.Assistant.AssistantColumnKind;

namespace VoxSpend.Core.Services.Assistant
{
    /// <summary>Who is asking. Built by the server from the signed-in user; the model never supplies any of it.</summary>
    public sealed record AssistantToolContext(Guid UserId, TimeZoneInfo TimeZone, CurrencyCode Currency);

    public sealed record AssistantToolInfo(string Name, string Usage);

    /// <summary>
    /// The fixed, read-only queries the assistant may run. Every query is filtered by <see cref="AssistantToolContext.UserId"/>,
    /// counts only expenses and income (not transfers between the user's own accounts), and reports amounts in the user's
    /// default currency. There is no tool that writes, and no argument that selects a user.
    /// </summary>
    public sealed class AssistantQueryTools
    {
        public const int MaxListRows = 50;
        private const int MaxBreakdownRows = 20;
        private const int MaxTextFilterLength = 100;
        /// <summary>Rows one tool call may read; totals over a larger range would be wrong, so it is refused.</summary>
        internal const int MaxRowsPerLoad = 5000;

        private const string From = "from";
        private const string To = "to";
        private const string Type = "type";
        private const string Limit = "limit";

        private sealed record ToolDefinition(
            string Name,
            string Usage,
            string[] Args,
            Func<AssistantToolArgs, AssistantToolContext, CancellationToken, Task<AssistantTable>> Run);

        private sealed record Row(
            string Description, decimal Amount, TransactionType Type, DateOnly Date, string Category, string Account);

        private readonly ITransactionRepository _transactions;
        private readonly ICurrencyRateService _currencyRates;
        private readonly Dictionary<string, ToolDefinition> _tools;

        public AssistantQueryTools(ITransactionRepository transactions, ICurrencyRateService currencyRates)
        {
            _transactions = transactions;
            _currencyRates = currencyRates;

            _tools = new ToolDefinition[]
            {
                new("get_totals",
                    "Total expenses, income, net and number of transactions. args: from, to",
                    new[] { From, To }, GetTotalsAsync),
                new("spending_by_category",
                    "Amount per category, largest first. args: from, to, type?, limit? (1-20, default 10)",
                    new[] { From, To, Type, Limit }, (a, c, ct) => BreakdownAsync("spending_by_category", "category", r => r.Category, a, c, ct)),
                new("spending_by_account",
                    "Amount per account, largest first. args: from, to, type?, limit? (1-20, default 10)",
                    new[] { From, To, Type, Limit }, (a, c, ct) => BreakdownAsync("spending_by_account", "account", r => r.Account, a, c, ct)),
                new("top_transactions",
                    "The largest single transactions. args: from, to, type?, limit? (1-20, default 5)",
                    new[] { From, To, Type, Limit }, TopTransactionsAsync),
                new("compare_periods",
                    "Total of two periods side by side, with the change. args: from, to, compareFrom, compareTo, type?",
                    new[] { From, To, "compareFrom", "compareTo", Type }, ComparePeriodsAsync),
                new("list_transactions",
                    $"Transactions matching a filter, newest first. args: from, to, text? (matches description or merchant), category?, type? (omit for both), limit? (1-{MaxListRows}, default 20)",
                    new[] { From, To, "text", "category", Type, Limit }, ListTransactionsAsync),
            }.ToDictionary(t => t.Name, StringComparer.Ordinal);
        }

        public IReadOnlyList<AssistantToolInfo> Catalog =>
            _tools.Values.Select(t => new AssistantToolInfo(t.Name, t.Usage)).ToList();

        /// <exception cref="AssistantToolException">Unknown tool or invalid arguments.</exception>
        public Task<AssistantTable> RunAsync(string toolName, JsonElement? args, AssistantToolContext context, CancellationToken cancellationToken)
        {
            if (!_tools.TryGetValue(toolName, out var tool))
                throw new AssistantToolException($"Unknown tool. Available: {string.Join(", ", _tools.Keys)}.");

            var parsed = AssistantToolArgs.Parse(args, tool.Args);
            return tool.Run(parsed, context, cancellationToken);
        }

        private async Task<AssistantTable> GetTotalsAsync(AssistantToolArgs args, AssistantToolContext context, CancellationToken ct)
        {
            var rows = await LoadAsync(context, args.GetRange(From, To, context.TimeZone), null, ct);
            var expenses = Sum(rows, TransactionType.Expense);
            var income = Sum(rows, TransactionType.Income);

            return Table("get_totals", context,
                new[] { Column("expenses", Kind.Money), Column("income", Kind.Money), Column("net", Kind.Money), Column("count", Kind.Number) },
                new[] { Values(("expenses", expenses), ("income", income), ("net", income - expenses), ("count", rows.Count)) });
        }

        private async Task<AssistantTable> BreakdownAsync(
            string tool, string labelKey, Func<Row, string> groupBy,
            AssistantToolArgs args, AssistantToolContext context, CancellationToken ct)
        {
            var range = args.GetRange(From, To, context.TimeZone);
            var flow = args.GetFlow(Type) ?? TransactionType.Expense;
            var limit = args.GetInt(Limit, 1, MaxBreakdownRows, 10);

            var rows = await LoadAsync(context, range, flow, ct);
            var total = rows.Sum(r => r.Amount);
            var groups = rows
                .GroupBy(groupBy)
                .Select(g => (Label: g.Key, Amount: g.Sum(r => r.Amount), Count: g.Count()))
                .OrderByDescending(g => g.Amount)
                .Take(limit)
                .Select(g => Values(
                    (labelKey, g.Label), ("amount", g.Amount), ("count", g.Count),
                    ("share", total == 0 ? 0m : Math.Round(g.Amount / total * 100, 1))))
                .ToList();

            return Table(tool, context,
                new[] { Column(labelKey, Kind.Text), Column("amount", Kind.Money), Column("count", Kind.Number), Column("share", Kind.Percent) },
                groups) with
            {
                Summary = new Dictionary<string, decimal> { ["total"] = total, ["groups"] = rows.Select(groupBy).Distinct().Count() },
                SuggestedChart = new AssistantChart(AssistantChart.Bar, labelKey, "amount"),
            };
        }

        private async Task<AssistantTable> TopTransactionsAsync(AssistantToolArgs args, AssistantToolContext context, CancellationToken ct)
        {
            var range = args.GetRange(From, To, context.TimeZone);
            var flow = args.GetFlow(Type) ?? TransactionType.Expense;
            var limit = args.GetInt(Limit, 1, MaxBreakdownRows, 5);

            var rows = (await LoadAsync(context, range, flow, ct))
                .OrderByDescending(r => r.Amount)
                .Take(limit);
            return TransactionTable("top_transactions", context, rows);
        }

        private async Task<AssistantTable> ListTransactionsAsync(AssistantToolArgs args, AssistantToolContext context, CancellationToken ct)
        {
            var range = args.GetRange(From, To, context.TimeZone);
            var text = args.GetText("text", MaxTextFilterLength);
            var category = args.GetText("category", MaxTextFilterLength);
            var flow = args.GetFlow(Type);
            var limit = args.GetInt(Limit, 1, MaxListRows, 20);

            var matches = (await LoadAsync(context, range, flow, ct))
                .Where(r => text is null || r.Description.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Where(r => category is null || r.Category.Contains(category, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var table = TransactionTable("list_transactions", context,
                matches.OrderByDescending(r => r.Date).Take(limit));
            return table with
            {
                Summary = new Dictionary<string, decimal> { ["matched"] = matches.Count, ["total"] = matches.Sum(r => r.Amount) },
            };
        }

        private async Task<AssistantTable> ComparePeriodsAsync(AssistantToolArgs args, AssistantToolContext context, CancellationToken ct)
        {
            var first = args.GetRange(From, To, context.TimeZone);
            var second = args.GetRange("compareFrom", "compareTo", context.TimeZone);
            var flow = args.GetFlow(Type) ?? TransactionType.Expense;

            var firstRows = await LoadAsync(context, first, flow, ct);
            var secondRows = await LoadAsync(context, second, flow, ct);
            var firstTotal = firstRows.Sum(r => r.Amount);
            var secondTotal = secondRows.Sum(r => r.Amount);

            var summary = new Dictionary<string, decimal> { ["change"] = firstTotal - secondTotal };
            if (secondTotal != 0)
                summary["changePercent"] = Math.Round((firstTotal - secondTotal) / secondTotal * 100, 1);

            return Table("compare_periods", context,
                new[] { Column("period", Kind.Text), Column("amount", Kind.Money), Column("count", Kind.Number) },
                new[]
                {
                    Values(("period", Label(first)), ("amount", firstTotal), ("count", firstRows.Count)),
                    Values(("period", Label(second)), ("amount", secondTotal), ("count", secondRows.Count)),
                }) with
            {
                Summary = summary,
                SuggestedChart = new AssistantChart(AssistantChart.Bar, "period", "amount"),
            };
        }

        /// <summary>The only place that reads transactions. The user filter is applied here, before anything else.</summary>
        private async Task<List<Row>> LoadAsync(AssistantToolContext context, DateRange range, TransactionType? flow, CancellationToken ct)
        {
            var userId = context.UserId;
            var query = _transactions.GetQueryable()
                .Where(t => t.UserId == userId
                            && t.TransactionDate >= range.StartUtc
                            && t.TransactionDate < range.EndUtcExclusive
                            && (t.Type == TransactionType.Expense || t.Type == TransactionType.Income));
            if (flow is { } type)
                query = query.Where(t => t.Type == type);

            var raw = await query
                .OrderByDescending(t => t.TransactionDate)
                .Take(MaxRowsPerLoad + 1)
                .Select(t => new
                {
                    Description = t.MerchantName == null || t.MerchantName == "" ? t.Description : t.Description + " (" + t.MerchantName + ")",
                    t.Amount,
                    t.Currency,
                    t.Type,
                    t.TransactionDate,
                    Category = t.Category.Name,
                    Account = t.Account.Name,
                })
                .ToListAsync(ct);

            // Every tool sums these rows in memory, so a cut-off list would give wrong totals. Tell the model to narrow
            // the range instead (it receives this message as the tool result).
            if (raw.Count > MaxRowsPerLoad)
                throw new AssistantToolException(
                    $"More than {MaxRowsPerLoad} transactions in this range. Use a shorter date range.");

            // One rate lookup per currency, not per row (a lookup can cost several queries)
            var rates = new Dictionary<CurrencyCode, decimal?>();
            foreach (var currency in raw.Select(t => t.Currency).Distinct().Where(c => c != context.Currency))
                rates[currency] = await _currencyRates.GetExchangeRateAsync(currency.ToString(), context.Currency.ToString());

            var rows = new List<Row>(raw.Count);
            foreach (var t in raw)
            {
                // Same rounding and no-rate fallback as ICurrencyRateService.ConvertCurrencyAsync
                var amount = t.Currency != context.Currency && rates[t.Currency] is { } rate
                    ? Math.Round(t.Amount * rate, 2)
                    : t.Amount;
                var localDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t.TransactionDate, context.TimeZone).DateTime);
                rows.Add(new Row(t.Description, amount, t.Type, localDate, t.Category, t.Account));
            }
            return rows;
        }

        private static AssistantTable TransactionTable(string tool, AssistantToolContext context, IEnumerable<Row> rows) =>
            Table(tool, context,
                new[]
                {
                    Column("date", Kind.Date), Column("description", Kind.Text), Column("category", Kind.Text),
                    Column("account", Kind.Text), Column("type", Kind.Text), Column("amount", Kind.Money),
                },
                rows.Select(r => Values(
                    ("date", r.Date.ToString(AssistantToolArgs.DateFormat)), ("description", r.Description), ("category", r.Category),
                    ("account", r.Account), ("type", r.Type == TransactionType.Income ? "income" : "expense"), ("amount", r.Amount)))
                .ToList());

        private static AssistantTable Table(
            string tool, AssistantToolContext context, AssistantColumn[] columns,
            IReadOnlyList<IReadOnlyDictionary<string, object?>> rows) =>
            new(tool, context.Currency.ToString(), columns, rows);

        private static AssistantColumn Column(string key, string kind) => new(key, kind);

        private static IReadOnlyDictionary<string, object?> Values(params (string Key, object? Value)[] values) =>
            values.ToDictionary(v => v.Key, v => v.Value);

        private static decimal Sum(IEnumerable<Row> rows, TransactionType type) =>
            rows.Where(r => r.Type == type).Sum(r => r.Amount);

        private static string Label(DateRange range) =>
            $"{range.From.ToString(AssistantToolArgs.DateFormat)} – {range.To.ToString(AssistantToolArgs.DateFormat)}";
    }
}
