using System.ComponentModel.DataAnnotations;

namespace VoxSpend.WebApi.Models.Requests
{
    /// <summary>
    /// Body of an OAuth callback or account-link request (Google, Microsoft)
    /// </summary>
    public class OAuthCallbackRequest
    {
        /// <summary>
        /// The authorization code returned by the provider
        /// </summary>
        [Required]
        public string Code { get; set; } = string.Empty;

        /// <summary>
        /// The redirect URI used for the OAuth flow
        /// </summary>
        [Required]
        public string RedirectUri { get; set; } = string.Empty;
    }
}
