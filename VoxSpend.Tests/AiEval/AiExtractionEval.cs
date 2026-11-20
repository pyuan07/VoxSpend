using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.TransactionExtraction;

namespace VoxSpend.Tests.AiEval;

/// <summary>
/// Runs every case in eval-cases.json against a real AI model and prints a score card.
/// Costs real API credits, so it only runs when asked for explicitly:
///
///   $env:OPENROUTER_API_KEY = "sk-or-..."
///   $env:AI_EVAL_MODEL = "deepseek/deepseek-r1:free"      # optional
///   $env:AI_EVAL_MIN_PASS_RATE = "0.8"                    # optional, fail the run below this
///   dotnet test VoxSpend.Tests --filter "Category=AiEval"
/// </summary>
[TestFixture]
[Category("AiEval")]
[Explicit("Calls a real AI model and costs API credits")]
public class AiExtractionEval
{
    private const string DefaultModel = "deepseek/deepseek-r1:free";

    [Test]
    public async Task Run()
    {
        var apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
            Assert.Ignore("Set OPENROUTER_API_KEY to run the AI evaluation.");

        var model = Environment.GetEnvironmentVariable("AI_EVAL_MODEL") ?? DefaultModel;
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AiSettings:OpenRouter:ApiKey"] = apiKey,
                ["AiSettings:OpenRouter:ModelName"] = model,
            })
            .Build();

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        var extractor = new TransactionExtractor(new OpenRouterService(http, settings));
        var suite = EvalSuite.Load();
        var context = suite.ToContext();

        var results = new List<CaseResult>();
        foreach (var evalCase in suite.Cases)
        {
            var timer = Stopwatch.StartNew();
            var extracted = await extractor.ExtractAsync(evalCase.Input, context);
            results.Add(ExtractionScorer.Score(evalCase, extracted, timer.Elapsed));
        }

        var report = new EvalReport(model, results);
        TestContext.Out.WriteLine(report.ToText());
        SaveReport(report);

        if (double.TryParse(Environment.GetEnvironmentVariable("AI_EVAL_MIN_PASS_RATE"), out var minPassRate))
            Assert.That(report.PassRate, Is.GreaterThanOrEqualTo(minPassRate), report.ToText());
    }

    private static void SaveReport(EvalReport report)
    {
        var fileName = $"ai-eval-{report.Model.Replace('/', '_').Replace(':', '_')}-{DateTime.Now:yyyyMMdd-HHmmss}.json";
        var path = Path.Combine(TestContext.CurrentContext.WorkDirectory, fileName);
        var json = JsonSerializer.Serialize(new
        {
            report.Model,
            report.PassRate,
            report.CountAccuracy,
            report.FieldAccuracy,
            report.AverageLatencyMs,
            Cases = report.Cases.Select(c => new { c.Id, c.Input, c.Passed, c.LatencyMs, c.Mistakes }),
        }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        File.WriteAllText(path, json);
        TestContext.Out.WriteLine($"Report saved to {path}");
    }
}
