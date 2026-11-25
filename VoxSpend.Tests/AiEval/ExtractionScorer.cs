using System.Globalization;
using System.Text;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.AiEval;

/// <summary>Compares what the AI extracted with what we expected, field by field.</summary>
public static class ExtractionScorer
{
    public static CaseResult Score(EvalCase evalCase, IReadOnlyList<CreateTransactionDto> actual, TimeSpan latency)
    {
        var result = new CaseResult(evalCase.Id, evalCase.Input, latency)
        {
            CountCorrect = actual.Count == evalCase.Expected.Count,
        };
        if (!result.CountCorrect)
            result.Mistakes.Add($"expected {evalCase.Expected.Count} transaction(s), got {actual.Count}");

        // Pair each expected transaction with the extracted one that has the same amount.
        var unmatched = actual.ToList();
        foreach (var expected in evalCase.Expected)
        {
            var match = unmatched.FirstOrDefault(a => Math.Abs(a.Amount - expected.Amount) < 0.01m);
            result.Check("amount", match != null, $"amount {expected.Amount} not found");
            if (match == null)
                continue;
            unmatched.Remove(match);

            var expectedType = expected.Type == "income" ? TransactionType.Income : TransactionType.Expense;
            result.Check("type", match.Type == expectedType, $"{expected.Amount}: type {match.Type}, expected {expectedType}");

            if (expected.CategoryIds is { Count: > 0 })
                result.Check("category", expected.CategoryIds.Contains(match.CategoryId),
                    $"{expected.Amount}: category {match.CategoryId}, expected {string.Join("/", expected.CategoryIds)}");

            if (expected.Date != null)
            {
                var actualDate = match.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                result.Check("date", actualDate == expected.Date, $"{expected.Amount}: date {actualDate}, expected {expected.Date}");
            }

            if (expected.AccountId != null)
                result.Check("account", match.AccountId == expected.AccountId,
                    $"{expected.Amount}: account {match.AccountId}, expected {expected.AccountId}");

            if (expected.Currency != null)
                result.Check("currency", match.Currency.ToString() == expected.Currency,
                    $"{expected.Amount}: currency {match.Currency}, expected {expected.Currency}");
        }

        return result;
    }
}

public sealed class CaseResult
{
    public CaseResult(string id, string input, TimeSpan latency)
    {
        Id = id;
        Input = input;
        LatencyMs = (long)latency.TotalMilliseconds;
    }

    public string Id { get; }
    public string Input { get; }
    public long LatencyMs { get; }
    public bool CountCorrect { get; set; }
    public List<string> Mistakes { get; } = new();

    /// <summary>field name → (checked, correct)</summary>
    public Dictionary<string, (int Checked, int Correct)> Fields { get; } = new();

    public bool Passed => CountCorrect && Mistakes.Count == 0;

    public void Check(string field, bool correct, string mistake)
    {
        var (checkedCount, correctCount) = Fields.GetValueOrDefault(field);
        Fields[field] = (checkedCount + 1, correctCount + (correct ? 1 : 0));
        if (!correct)
            Mistakes.Add(mistake);
    }
}

public sealed class EvalReport
{
    public EvalReport(string model, IReadOnlyList<CaseResult> cases)
    {
        Model = model;
        Cases = cases;
    }

    public string Model { get; }
    public IReadOnlyList<CaseResult> Cases { get; }

    public double PassRate => Ratio(Cases.Count(c => c.Passed), Cases.Count);
    public double CountAccuracy => Ratio(Cases.Count(c => c.CountCorrect), Cases.Count);
    public double AverageLatencyMs => Cases.Count == 0 ? 0 : Cases.Average(c => c.LatencyMs);

    public Dictionary<string, double> FieldAccuracy =>
        Cases.SelectMany(c => c.Fields)
            .GroupBy(f => f.Key)
            .ToDictionary(g => g.Key, g => Ratio(g.Sum(f => f.Value.Correct), g.Sum(f => f.Value.Checked)));

    public string ToText()
    {
        var text = new StringBuilder();
        text.AppendLine($"Model: {Model}");
        text.AppendLine($"Cases passed:     {PassRate:P0} ({Cases.Count(c => c.Passed)}/{Cases.Count})");
        text.AppendLine($"Right # of txns:  {CountAccuracy:P0}");
        foreach (var (field, accuracy) in FieldAccuracy.OrderBy(f => f.Key))
            text.AppendLine($"{field,-17} {accuracy:P0}");
        text.AppendLine($"Avg latency:      {AverageLatencyMs:F0} ms");
        text.AppendLine();
        foreach (var failed in Cases.Where(c => !c.Passed))
            text.AppendLine($"FAIL {failed.Id}: \"{failed.Input}\" → {string.Join("; ", failed.Mistakes)}");
        return text.ToString();
    }

    private static double Ratio(int part, int total) => total == 0 ? 1 : (double)part / total;
}
