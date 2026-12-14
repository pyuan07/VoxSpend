using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.AudioPipeline;
using VoxSpend.Core.Services.TransactionExtraction;
using VoxSpend.Core.Services.Voices;
using VoxSpend.Data.Enums;
using VoxSpend.Tests.AiEval;

namespace VoxSpend.Tests.AudioCompare;

/// <summary>
/// Runs one local recording through BOTH voice pipelines and prints their JSON output, latency and tokens side by side.
/// Calls paid APIs, so it only runs when asked for explicitly. A side whose credentials are missing is skipped.
///
///   # the recording (required); the MIME type comes from the extension unless AUDIO_COMPARE_MIME is set
///   export AUDIO_COMPARE_FILE=~/recordings/lunch.webm
///   export AUDIO_COMPARE_LANGUAGE=cn                 # optional: en | cn | tw (default: auto)
///
///   # legacy = speech-to-text + LLM
///   export AUDIO_COMPARE_STT=azure                   # azure (default) | deepgram
///   export AZURE_SPEECH_KEY=...  AZURE_SPEECH_REGION=southeastasia     # or DEEPGRAM_API_KEY=...
///   export AI_EVAL_PROVIDER=openrouter  OPENROUTER_API_KEY=...  AI_EVAL_MODEL=...   # as for the AI eval suite
///
///   # vertex_ai = audio straight to Gemini: Vertex AI with Application Default Credentials...
///   export VERTEX_AI_PROJECT_ID=my-project  VERTEX_AI_LOCATION=asia-southeast1  VERTEX_AI_MODEL=gemini-2.5-flash
///   export GOOGLE_APPLICATION_CREDENTIALS=/path/to/service-account.json   # or: gcloud auth application-default login
///   # ...or the Gemini API with a key (used when VERTEX_AI_PROJECT_ID is unset), like a user's own key
///   export GEMINI_API_KEY=...
///
///   dotnet test VoxSpend.Tests --filter "Category=AudioCompare" --logger "console;verbosity=detailed"
///
/// Uses the seeded categories and the eval suite's accounts, with "today" = now in AUDIO_COMPARE_TIME_ZONE
/// (default Asia/Kuala_Lumpur). Nothing is saved.
/// </summary>
[TestFixture]
[Category("AudioCompare")]
[Explicit("Calls paid speech and AI APIs")]
public class AudioPipelineComparison
{
    private static readonly JsonSerializerOptions PrintJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    [Test]
    public async Task CompareLegacyAndVertexAi()
    {
        var path = Env("AUDIO_COMPARE_FILE");
        if (path == null)
            Assert.Ignore("Set AUDIO_COMPARE_FILE to a recording (see the class comment for the other variables).");
        path = path!.StartsWith('~') ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[1..].TrimStart('/')) : path;
        if (!File.Exists(path))
            Assert.Fail($"AUDIO_COMPARE_FILE not found: {path}");

        var audio = new AudioInput(await File.ReadAllBytesAsync(path),
            AudioMimeTypes.Normalize(Env("AUDIO_COMPARE_MIME") ?? MimeFromExtension(path)), Env("AUDIO_COMPARE_LANGUAGE"));
        var context = Context();
        var output = TestContext.Out;
        output.WriteLine($"Recording: {Path.GetFileName(path)} ({audio.SizeBytes:N0} bytes, {audio.MimeType}), language {audio.Language ?? "auto"}");
        output.WriteLine($"Today: {context.Now:yyyy-MM-dd HH:mm} {context.TimeZone.Id}");

        var results = new List<(string Name, Stopwatch Time, AudioExtractionResult? Result, Exception? Error)>();
        foreach (var (name, create) in new (string, Func<IAudioTransactionPipeline?>)[] { ("legacy", Legacy), ("vertex_ai", Direct) })
        {
            var pipeline = create();
            if (pipeline == null)
            {
                output.WriteLine($"{Environment.NewLine}=== {name}: skipped (credentials not set) ===");
                continue;
            }

            var timer = Stopwatch.StartNew();
            try
            {
                var result = await pipeline.ExtractAsync(audio, () => Task.FromResult(context));
                timer.Stop();
                results.Add((name, timer, result, null));
            }
            catch (Exception ex)
            {
                timer.Stop();
                results.Add((name, timer, null, ex));
            }
            finally
            {
                (pipeline as IDisposable)?.Dispose();
            }

            var last = results[^1];
            output.WriteLine($"{Environment.NewLine}=== {name} via {pipeline.Backend}/{pipeline.Model}: {last.Time.ElapsedMilliseconds:N0} ms ===");
            if (last.Error != null)
            {
                output.WriteLine($"FAILED ({(last.Error as AudioPipelineException)?.ErrorType ?? last.Error.GetType().Name}): {last.Error.Message}");
                if (last.Error.InnerException != null)
                    output.WriteLine($"  cause: {last.Error.InnerException.GetType().Name}: {last.Error.InnerException.Message}");
                continue;
            }

            var r = last.Result!;
            output.WriteLine($"transcript: {r.Transcript}");
            output.WriteLine($"tokens: in {r.Usage?.InputTokens?.ToString() ?? "n/a"}, out {r.Usage?.OutputTokens?.ToString() ?? "n/a"}");
            output.WriteLine(JsonSerializer.Serialize(r.Drafts.Select(d => new
            {
                d.Description, d.Amount, d.Currency, d.Type, Date = d.Date.ToString("yyyy-MM-dd HH:mm"),
                Category = context.Categories.FirstOrDefault(c => c.Id == d.CategoryId)?.Name ?? d.CategoryId.ToString(),
                Account = context.Accounts.FirstOrDefault(a => a.Id == d.AccountId)?.Name ?? d.AccountId.ToString(),
                d.Notes, d.ProcessedText, d.Confidence,
            }), PrintJson));
        }

        if (results.Count == 0)
            Assert.Ignore("No pipeline had credentials; see the class comment.");

        output.WriteLine($"{Environment.NewLine}=== Summary ===");
        foreach (var (name, time, result, error) in results)
            output.WriteLine($"{name,-10} {time.ElapsedMilliseconds,7:N0} ms  {(error == null ? $"{result!.Drafts.Count} transaction(s)" : "failed")}");
    }

    private static IAudioTransactionPipeline? Legacy()
    {
        var stt = (Env("AUDIO_COMPARE_STT") ?? "azure").ToLowerInvariant();
        var provider = (Env("AI_EVAL_PROVIDER") ?? AiProviders.OpenRouter).ToLowerInvariant();
        var aiKey = Env($"{provider.ToUpperInvariant()}_API_KEY");
        var sttKey = Env(stt == "deepgram" ? "DEEPGRAM_API_KEY" : "AZURE_SPEECH_KEY");
        if (aiKey == null || sttKey == null || !AiProviders.All.Contains(provider))
            return null;

        var section = $"AiSettings:{AiProviders.SectionName(provider)}";
        var settings = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{section}:ApiKey"] = aiKey,
            [$"{section}:ModelName"] = Env("AI_EVAL_MODEL"),
            ["AzureSpeechSettings:SubscriptionKey"] = sttKey,
            ["AzureSpeechSettings:Region"] = Env("AZURE_SPEECH_REGION") ?? "southeastasia",
            ["DeepgramSettings:ApiKey"] = sttKey,
            ["VoiceSettings:DefaultLanguage"] = "cn",
        }).Build();

        var http = new SimpleHttpClientFactory();
        IVoiceService voice = stt == "deepgram" ? new DeepgramVoiceService(settings, http) : new AzureSpeechVoiceService(settings, http);
        var ai = AiServiceProvider.Create(AiProviderOptions.FromConfiguration(settings, provider), http.CreateClient(""));
        return new LegacySttLlmProcessor(voice, ai);
    }

    private static IAudioTransactionPipeline? Direct()
    {
        var options = AudioPipelineOptions.FromConfiguration(new ConfigurationBuilder().AddEnvironmentVariables().Build());
        var factory = new GoogleGenAiAudioClientFactory(options);
        IGeminiAudioClient? client = options.Vertex.ProjectId != null
            ? factory.Vertex()
            : Env("GEMINI_API_KEY") is { } key ? factory.WithApiKey(key, options.Vertex.Model) : null;
        return client == null ? null : new DisposingProcessor(new VertexAiAudioProcessor(client, new FfmpegAudioTranscoder()), factory, client);
    }

    private static ExtractionContext Context()
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(Env("AUDIO_COMPARE_TIME_ZONE") ?? "Asia/Kuala_Lumpur");
        var suite = EvalSuite.Load();
        return new ExtractionContext(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone), timeZone,
            Enum.Parse<CurrencyCode>(suite.DefaultCurrency), EvalSuite.SeededCategories(), suite.Accounts);
    }

    private static string MimeFromExtension(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".wav" => "audio/wav",
        ".mp3" => "audio/mp3",
        ".m4a" or ".mp4" => "audio/mp4",
        ".ogg" or ".opus" => "audio/ogg",
        ".flac" => "audio/flac",
        ".aac" => "audio/aac",
        _ => "audio/webm",
    };

    private static string? Env(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value ? value : null;

    private sealed class SimpleHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new() { Timeout = TimeSpan.FromMinutes(2) };
    }

    /// <summary>Disposes the SDK clients after the run.</summary>
    private sealed class DisposingProcessor(IAudioTransactionPipeline inner, params IDisposable[] owned) : IAudioTransactionPipeline, IDisposable
    {
        public string Provider => inner.Provider;
        public string Backend => inner.Backend;
        public string Model => inner.Model;

        public Task<AudioExtractionResult> ExtractAsync(AudioInput audio, Func<Task<ExtractionContext>> loadContext, CancellationToken cancellationToken = default) =>
            inner.ExtractAsync(audio, loadContext, cancellationToken);

        public void Dispose()
        {
            foreach (var disposable in owned)
                disposable.Dispose();
        }
    }
}
