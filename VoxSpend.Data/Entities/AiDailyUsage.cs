namespace VoxSpend.Data.Entities
{
    /// <summary>
    /// How many AI requests a user made on the server's API key on one UTC day, for the daily limit
    /// (<c>AiSettings:DailyServerRequestLimit</c>). Requests on the user's own key are not counted.
    /// </summary>
    public class AiDailyUsage
    {
        public Guid UserId { get; set; }

        /// <summary>The UTC day counted</summary>
        public DateOnly UsageDate { get; set; }

        public int Count { get; set; }
    }
}
