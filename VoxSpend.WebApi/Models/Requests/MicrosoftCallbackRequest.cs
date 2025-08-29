using System.ComponentModel.DataAnnotations;

namespace VoxSpend.WebApi.Models.Requests
{
    /// <summary>
    /// Request model for Microsoft OAuth callback
    /// </summary>
    public class MicrosoftCallbackRequest
    {
        /// <summary>
        /// The authorization code returned by Microsoft OAuth
        /// </summary>
        [Required]
        public string Code { get; set; }

        /// <summary>
        /// The redirect URI used for the OAuth flow
        /// </summary>
        [Required]
        public string RedirectUri { get; set; }
    }
}