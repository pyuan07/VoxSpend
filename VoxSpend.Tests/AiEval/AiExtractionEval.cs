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
///   $env:AI_EVAL_PROVIDER = "openrouter"   # optional: openrouter (default) | openai | anthropic | gemini
///   $env:OPENROUTER_API_KEY = "sk-or-..."  # key for the chosen provider: OPENROUTER_ / OPENAI_ / ANTHROPIC_ / GEMINI_API_KEY
///   $env:AI_EVAL_MODEL = "google/gemini-2.5-flash"   # optional, defaults to the provider's default model
///   $env:AI_EVAL_MIN_PASS_RATE = "0.8"     # optional, fail the run below this
///   dotnet test VoxSpend.Tests --filter "Category=AiEval"
/// </summary>
[TestFixture]
[Category("AiEval")]
[Explicit("Calls a real AI model and costs API credits")]
public class AiExtractionEval
{
    [Test]
    public async Task Run()
    {
        var provider = (Environment.GetEnvironmentVariable("AI_EVAL_PROVIDER") ?? AiProviders.OpenRouter).Trim().ToLowerInvariant();
        if (!AiProviders.All.Contains(provider))
            Assert.Fail($"AI_EVAL_PROVIDER must be one of: {string.Join(", ", AiProviders.All)}.");

        var keyVariable = $"{provider.ToUpperInvariant()}_API_KEY";
        var apiKey = Environment.GetEnvironmentVariable(keyVariable);
        if (string.IsNullOrWhiteSpace(apiKey))
            Assert.Ignore($"Set {keyVariable} to run the AI evaluation against {provider}.");

        var section = $"AiSettings:{AiProviders.SectionName(provider)}";
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{section}:ApiKey"] = apiKey,
                [$"{section}:ModelName"] = Environment.GetEnvironmentVariable("AI_EVAL_MODEL"),
            })
            .Build();

        using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        var ai = AiServiceProvider.Create(AiProviderOptions.FromConfiguration(settings, provider), http);
        var model = $"{ai.Name}/{ai.Model}";
        var extractor = new TransactionExtractor(ai);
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
