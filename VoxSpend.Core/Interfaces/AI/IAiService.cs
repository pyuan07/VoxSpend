namespace VoxSpend.Core.Interfaces.AI
{
    public interface IAiService
    {
        /// <summary>Provider id, e.g. "openrouter", "openai", "anthropic", "gemini".</summary>
        string Name { get; }

        /// <summary>The model this instance calls.</summary>
        string Model { get; }

        /// <summary>Sends the prompt and parses the model's reply as <typeparamref name="T"/>. Returns default when the call fails or the reply is not valid JSON.</summary>
        Task<T?> ProcessAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300);
        Task<IEnumerable<T>?> ProcessCollectionAsync<T>(string inputText, string systemPrompt, float temperature = 0.1f, int maxTokens = 300);
    }
}
