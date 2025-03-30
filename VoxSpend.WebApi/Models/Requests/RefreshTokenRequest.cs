using System.ComponentModel.DataAnnotations;

namespace VoxSpend.WebApi.Models.Requests
{
    /// <summary>
    /// Request model for refreshing an authentication token
    /// </summary>
    public class RefreshTokenRequest
    {
        /// <summary>
        /// The refresh token used to acquire a new JWT token
        /// </summary>
        [Required(ErrorMessage = "Refresh token is required")]
        public string RefreshToken { get; set; }
    }
} 