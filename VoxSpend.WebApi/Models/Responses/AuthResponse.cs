namespace VoxSpend.WebApi.Models.Responses
{
    /// <summary>
    /// Authentication response containing token information
    /// </summary>
    public class AuthResponse
    {
        /// <summary>
        /// JWT Authentication token
        /// </summary>
        public string Token { get; set; } = string.Empty;

        /// <summary>
        /// Always null: the refresh token travels only in the HTTP-only cookie
        /// </summary>
        public string? RefreshToken { get; set; }
    }
}
