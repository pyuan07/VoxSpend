namespace VoxSpend.Core.Services.AudioPipeline
{
    /// <summary>One Gemini <c>generateContent</c> call with inline audio and a JSON response schema.</summary>
    public interface IGeminiAudioClient : IDisposable
    {
        /// <summary>"vertex" (server, Application Default Credentials) or "gemini_api" (a user's own API key).</summary>
        string Backend { get; }

        string Model { get; }

        /// <summary>Returns the model's JSON text. Throws on transport or API errors.</summary>
        Task<GeminiAudioReply> GenerateAsync(byte[] audio, string mimeType, string systemPrompt, CancellationToken cancellationToken = default);
    }

    public sealed record GeminiAudioReply(string? Json, TokenUsage Usage, string? FinishReason = null);

    /// <summary>Creates <see cref="IGeminiAudioClient"/>s. Singleton: the Vertex client (and its credentials) is created once and shared.</summary>
    public interface IGeminiAudioClientFactory
    {
        /// <summary>
        /// Gemini on Vertex AI with the server's Google credentials, shared by all requests: the caller must not dispose it.
        /// Missing credentials surface on the first call, not here.
        /// </summary>
        IGeminiAudioClient Vertex();

        /// <summary>The Gemini API with a user's own key; dispose after the request.</summary>
        IGeminiAudioClient WithApiKey(string apiKey, string model);
    }
}
