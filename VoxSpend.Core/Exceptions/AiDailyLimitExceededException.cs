namespace VoxSpend.Core.Exceptions
{
    /// <summary>
    /// The user has used all of today's AI requests on the server's key (<c>AiSettings:DailyServerRequestLimit</c>).
    /// Mapped to 429; requests on the user's own key are never limited.
    /// </summary>
    public class AiDailyLimitExceededException : DomainException
    {
        public const string Code = "AI_DAILY_LIMIT";

        public AiDailyLimitExceededException(string message) : base(message, Code)
        {
        }
    }
}
