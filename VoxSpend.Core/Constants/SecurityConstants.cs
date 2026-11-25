namespace VoxSpend.Core.Constants
{
    /// <summary>
    /// Security-related constants for the application
    /// </summary>
    public static class SecurityConstants
    {
        /// <summary>
        /// JWT token types for validation
        /// </summary>
        public static class TokenTypes
        {
            public const string EmailVerification = "email_verification";
            public const string PasswordReset = "password_reset";
            public const string IssuedAt = "iat";
        }

        /// <summary>
        /// OAuth-related constants
        /// </summary>
        public static class OAuth
        {
            public const string GoogleProvider = "Google";
            public const string MicrosoftProvider = "Microsoft";
        }

        /// <summary>
        /// Cookie settings
        /// </summary>
        public static class Cookies
        {
            public const string RefreshToken = "refreshToken";
            public const string AuthPath = "/api/auth";

            /// <summary>
            /// Header the SPA sends on every API call. Endpoints authenticated only by the refresh cookie
            /// require it: a custom header forces a CORS preflight, which other sites fail, so a cross-site
            /// form or image request cannot use the cookie (CSRF), even when SameSite=None.
            /// </summary>
            public const string ClientHeader = "X-VoxSpend-Client";
            public const int RefreshTokenExpiryDays = 7;
        }

        /// <summary>
        /// Suspicious URI patterns that indicate potential attacks
        /// </summary>
        public static readonly string[] SuspiciousUriPatterns = 
        {
            "javascript:",
            "data:",
            "vbscript:",
            "file:",
            "ftp:",
            "//",
            "%2f%2f",
            "\\\\",
            "%5c%5c"
        };

        /// <summary>
        /// Default allowed development ports for localhost
        /// </summary>
        public static readonly int[] AllowedDevPorts = { 3000, 3001, 5000, 5001, 5173, 8080, 8081, 9000 };

        /// <summary>
        /// Standard HTTP/HTTPS ports
        /// </summary>
        public static readonly int[] StandardPorts = { 80, 443 };
    }
}