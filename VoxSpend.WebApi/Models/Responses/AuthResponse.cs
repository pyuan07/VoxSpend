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
        public string Token { get; set; }

        /// <summary>
        /// Refresh token for obtaining new authentication tokens
        /// </summary>
        public string RefreshToken { get; set; }
    }
}
