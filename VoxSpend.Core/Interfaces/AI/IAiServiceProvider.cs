namespace VoxSpend.Core.Interfaces.AI
{
    /// <summary>Optional per-request choice of AI provider and model. Nulls mean "use the configured default".</summary>
    public sealed record AiSelection(string? Provider = null, string? Model = null);

    public sealed record AiProviderInfo(string Name, string DefaultModel);

    /// <summary>
    /// Hands out an <see cref="IAiService"/> for the configured default provider (<c>AiSettings:DefaultProvider</c>)
    /// or for one picked per request. Only providers with an API key configured can be picked.
    /// </summary>
    public interface IAiServiceProvider
    {
        string DefaultProvider { get; }

        /// <summary>Providers that have an API key configured.</summary>
        IReadOnlyList<AiProviderInfo> GetAvailableProviders();

        /// <exception cref="VoxSpend.Core.Exceptions.AiProviderUnavailableException">
        /// The provider is unknown or has no API key, or the model override is not allowed.
        /// </exception>
        IAiService Get(string? provider = null, string? model = null);
    }
}
