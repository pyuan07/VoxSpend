using System.Text.Json;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Data.Configurations;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.AiEval;

/// <summary>The evaluation cases in eval-cases.json, plus the fixed user context they are run against.</summary>
public sealed class EvalSuite
{
    public DateTime Today { get; set; }
    public string TimeZone { get; set; } = "UTC";
    public string DefaultCurrency { get; set; } = "MYR";
    public List<AccountOption> Accounts { get; set; } = new();
    public List<EvalCase> Cases { get; set; } = new();

    public static EvalSuite Load()
    {
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "AiEval", "eval-cases.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<EvalSuite>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("eval-cases.json is empty");
    }

    /// <summary>Same categories the real database is seeded with.</summary>
    public static IReadOnlyList<CategoryOption> SeededCategories() =>
        DefaultCategories.GetSeedData()
            .Select(c => new CategoryOption(c.Id, c.Name, c.Description ?? "", c.Type))
            .ToList();

    public ExtractionContext ToContext()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(TimeZone);
        var now = new DateTimeOffset(Today, timeZone.GetUtcOffset(Today));
        return new ExtractionContext(now, timeZone, Enum.Parse<CurrencyCode>(DefaultCurrency), SeededCategories(), Accounts);
    }
}

public sealed class EvalCase
{
    public string Id { get; set; } = "";
    public string Input { get; set; } = "";
    public List<ExpectedTransaction> Expected { get; set; } = new();
}

/// <summary>What a correct answer looks like. Null fields are not checked.</summary>
public sealed class ExpectedTransaction
{
    public decimal Amount { get; set; }
    public string Type { get; set; } = "expense";

    /// <summary>Any of these categories counts as correct (some notes are genuinely ambiguous).</summary>
    public List<int>? CategoryIds { get; set; }

    public string? Date { get; set; }
    public int? AccountId { get; set; }
    public string? Currency { get; set; }
}
