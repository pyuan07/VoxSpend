namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// The requested AI provider or model cannot be used (unknown, no API key configured, or override not allowed).
    /// Derives from <see cref="InvalidOperationException"/> so controllers answer 400 with the message.
    /// </summary>
    public class AiProviderUnavailableException : InvalidOperationException
    {
        public AiProviderUnavailableException(string message) : base(message)
        {
        }
    }
}
