using Google.GenAI;
using Google.GenAI.Types;
using GType = Google.GenAI.Types.Type;

namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>
    /// <see cref="IGeminiAudioClient"/> over Google's official Gen AI SDK (<c>Google.GenAI</c>), which speaks to both
    /// Vertex AI and the Gemini API with the same request shape.
    /// </summary>
    public sealed class GoogleGenAiAudioClient : IGeminiAudioClient
    {
        /// <summary>Room for the transcript and every transaction, plus thinking tokens on 2.5 models.</summary>
        internal const int MaxOutputTokens = 8192;

        private const string UserInstruction = "Extract the transactions from this recording.";

        private readonly Func<Client> _createClient;
        private readonly object _lock = new();
        private readonly int? _thinkingBudget;
        private Client? _client;

        /// <param name="createClient">
        /// Called on the first request, not here: the Vertex client loads Application Default Credentials when it is
        /// built and throws if there are none. Built inside the call, that is a normal pipeline failure (which can fall
        /// back to legacy), and a failed attempt is retried on the next request instead of being cached.
        /// </param>
        public GoogleGenAiAudioClient(Func<Client> createClient, string backend, string model, int? thinkingBudget)
        {
            _createClient = createClient;
            Backend = backend;
            Model = model;
            _thinkingBudget = thinkingBudget;
        }

        public string Backend { get; }
        public string Model { get; }

        public async Task<GeminiAudioReply> GenerateAsync(byte[] audio, string mimeType, string systemPrompt, CancellationToken cancellationToken = default)
        {
            var content = new Content
            {
                Role = "user",
                Parts = new List<Part>
                {
                    new() { InlineData = new Blob { Data = audio, MimeType = mimeType } },
                    new() { Text = UserInstruction },
                },
            };

            var response = await GetClient().Models.GenerateContentAsync(Model, content, BuildConfig(systemPrompt, _thinkingBudget), cancellationToken);

            var usage = response.UsageMetadata;
            var output = usage?.CandidatesTokenCount is null && usage?.ThoughtsTokenCount is null
                ? (int?)null
                : (usage.CandidatesTokenCount ?? 0) + (usage.ThoughtsTokenCount ?? 0);
            var finishReason = response.Candidates?.FirstOrDefault()?.FinishReason?.ToString();

            return new GeminiAudioReply(response.Text, new TokenUsage(usage?.PromptTokenCount, output), finishReason);
        }

        internal static GenerateContentConfig BuildConfig(string systemPrompt, int? thinkingBudget) => new()
        {
            SystemInstruction = new Content { Parts = new List<Part> { new() { Text = systemPrompt } } },
            Temperature = 0f,
            MaxOutputTokens = MaxOutputTokens,
            // Native structured output: the reply is always JSON matching the schema, no markdown to strip
            ResponseMimeType = "application/json",
            ResponseSchema = ResponseSchema,
            ThinkingConfig = thinkingBudget is { } budget ? new ThinkingConfig { ThinkingBudget = budget } : null,
        };

        /// <summary>
        /// <see cref="DirectAudioResponse"/>: the transcript first (the model listens before it extracts), then the
        /// same fields as <see cref="TransactionExtraction.ExtractedTransaction"/>.
        /// </summary>
        internal static readonly Schema ResponseSchema = new()
        {
            Type = GType.Object,
            Properties = new Dictionary<string, Schema>
            {
                ["transcript"] = new() { Type = GType.String, Description = "The main speaker's words as spoken, without filler words." },
                ["transactions"] = new()
                {
                    Type = GType.Array,
                    Items = new Schema
                    {
                        Type = GType.Object,
                        Properties = new Dictionary<string, Schema>
                        {
                            ["description"] = new() { Type = GType.String },
                            ["amount"] = new() { Type = GType.Number },
                            ["currency"] = new() { Type = GType.String, Nullable = true },
                            ["type"] = new() { Type = GType.String, Enum = new List<string> { "expense", "income" } },
                            ["date"] = new() { Type = GType.String, Description = "yyyy-MM-dd" },
                            ["time"] = new() { Type = GType.String, Nullable = true, Description = "HH:mm" },
                            ["categoryId"] = new() { Type = GType.Integer, Nullable = true },
                            ["accountId"] = new() { Type = GType.Integer, Nullable = true },
                            ["notes"] = new() { Type = GType.String, Nullable = true },
                            ["sourceText"] = new() { Type = GType.String },
                            ["confidence"] = new() { Type = GType.Number },
                        },
                        Required = new List<string> { "description", "amount", "type", "date", "categoryId", "sourceText", "confidence" },
                        PropertyOrdering = new List<string>
                        {
                            "description", "amount", "currency", "type", "date", "time", "categoryId", "accountId", "notes", "sourceText", "confidence",
                        },
                    },
                },
            },
            Required = new List<string> { "transcript", "transactions" },
            PropertyOrdering = new List<string> { "transcript", "transactions" },
        };

        private Client GetClient()
        {
            if (_client != null)
                return _client;
            lock (_lock)
                return _client ??= _createClient();
        }

        public void Dispose()
        {
            lock (_lock)
            {
                _client?.Dispose();
                _client = null;
            }
        }
    }

    /// <inheritdoc />
    public sealed class GoogleGenAiAudioClientFactory : IGeminiAudioClientFactory, IDisposable
    {
        private readonly VertexAiOptions _vertex;
        private readonly GoogleGenAiAudioClient _vertexClient;

        public GoogleGenAiAudioClientFactory(AudioPipelineOptions options)
        {
            _vertex = options.Vertex;
            _vertexClient = new GoogleGenAiAudioClient(CreateVertexClient, "vertex", _vertex.Model, _vertex.ThinkingBudget);
        }

        public IGeminiAudioClient Vertex() => _vertexClient;

        public IGeminiAudioClient WithApiKey(string apiKey, string model) =>
            new GoogleGenAiAudioClient(() => new Client(vertexAI: false, apiKey: apiKey, httpOptions: HttpOptions()),
                "gemini_api", model, _vertex.ThinkingBudget);

        private Client CreateVertexClient()
        {
            if (string.IsNullOrWhiteSpace(_vertex.ProjectId))
                throw new InvalidOperationException("AudioPipeline:Vertex:ProjectId (VERTEX_AI_PROJECT_ID) is not set.");

            // No credential passed: the SDK uses Application Default Credentials (GOOGLE_APPLICATION_CREDENTIALS, the
            // attached service account, or gcloud's application-default login) and throws ArgumentException without any
            return new Client(vertexAI: true, project: _vertex.ProjectId, location: _vertex.Location, httpOptions: HttpOptions());
        }

        private HttpOptions HttpOptions() => new() { Timeout = _vertex.TimeoutSeconds * 1000 };

        public void Dispose() => _vertexClient.Dispose();
    }
}
