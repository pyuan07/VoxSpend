namespace VoxSpend.Core.Exceptions
{
    /// <summary>The public demo is switched off or full (section <c>Demo</c>). Mapped to 503.</summary>
    public class DemoUnavailableException : DomainException
    {
        public const string Code = "DEMO_UNAVAILABLE";

        public DemoUnavailableException(string message) : base(message, Code)
        {
        }
    }
}
