using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data.Entities;
using Microsoft.Extensions.Caching.Memory;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Implementation of the authentication service
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly IUserService _userService;
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private const char SALT_SEPARATOR = ':';
        private static readonly MemoryCache _resetTokenCache = new MemoryCache(new MemoryCacheOptions());
        private const int TOKEN_EXPIRY_MINUTES = 30;

        public AuthService(IUserService userService, IConfiguration configuration, IHttpClientFactory httpClientFactory)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        }

        public async Task<(string Token, string RefreshToken)> AuthenticateAsync(string email, string password)
        {
            var user = await _userService.GetUserByEmailAsync(email);
            if (user == null)
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            if (!VerifyPasswordHash(password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Invalid email or password");
            }

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = GenerateJwtToken(user);
            var refreshToken = GenerateRefreshToken();

            // Store refresh token in cache (24 hours expiry)
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromHours(24));
            
            _resetTokenCache.Set($"refresh_{refreshToken}", user.Id.ToString(), cacheEntryOptions);

            return (token, refreshToken);
        }

        public string? GetUserIdFromToken(string token)
        {
            try
            {
                if (token == null)
                    return null;

                if (!token.Contains('.'))
                    return token;

                if (token.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                    token = token.Substring(7);

                var tokenHandler = new JwtSecurityTokenHandler();
                var jwtToken = tokenHandler.ReadJwtToken(token);

                var userIdClaim = jwtToken.Claims.FirstOrDefault(x =>
                    x.Type == JwtRegisteredClaimNames.NameId ||
                    x.Type == ClaimTypes.NameIdentifier);

                return userIdClaim?.Value;
            }
            catch
            {
                return null;
            }
        }

        public async Task<bool> RegisterUserAsync(RegisterUserDto registerUserDto)
        {
            string passwordHash = CreatePasswordHash(registerUserDto.Password);

            await _userService.CreateUserAsync(registerUserDto.Email, registerUserDto.Username, passwordHash, registerUserDto.DefaultCurrency);
            return true;
        }


        public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
        {
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new ArgumentException("User not found");
            }

            if (!VerifyPasswordHash(currentPassword, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Invalid current password");
            }

            // Create new password hash
            string passwordHash = CreatePasswordHash(newPassword);
            user.PasswordHash = passwordHash;

            await _userService.UpdateUser(user);
            return true;
        }

        public async Task<bool> VerifyEmailAsync(string email, string token)
        {
            // Find the user with the given email
            var user = await _userService.GetUserByEmailAsync(email);

            if (user == null)
            {
                throw new ArgumentException("User not found");
            }
            //TODO: Verify the token and expiration time
            user.IsEmailVerified = true;
            await _userService.UpdateUser(user);

            return true;
        }

        public async Task<bool> ForgotPasswordAsync(string email)
        {
            // Find the user with the given email
            var user = await _userService.GetUserByEmailAsync(email);

            if (user == null)
            {
                // For security reasons, don't tell the client that the email doesn't exist
                // Just return true as if we sent an email
                return true;
            }

            var resetToken = GenerateResetToken();
            
            // Store token in memory cache with expiration
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(TOKEN_EXPIRY_MINUTES));
            
            // Use email as the key for the token
            _resetTokenCache.Set(resetToken, email, cacheEntryOptions);

            // TODO: In a real application, send an email with the reset token/link

            return true;
        }

        public async Task<bool> ResetPasswordAsync(string token, string newPassword)
        {
            // Check if token exists in cache and retrieve associated email
            if (!_resetTokenCache.TryGetValue(token, out string email))
            {
                return false; // Token not found or expired
            }

            // Find the user with the given email
            var user = await _userService.GetUserByEmailAsync(email);

            if (user == null)
            {
                return false;
            }

            // Update the password
            string passwordHash = CreatePasswordHash(newPassword);
            user.PasswordHash = passwordHash;

            await _userService.UpdateUser(user);
            
            // Remove the token from cache after successful password reset
            _resetTokenCache.Remove(token);
            
            return true;
        }


        public async Task<(string Token, string RefreshToken)> RefreshTokenAsync(string refreshToken)
        {
            // Check if refresh token exists in cache
            if (!_resetTokenCache.TryGetValue($"refresh_{refreshToken}", out object cachedUserIdObj) || 
                cachedUserIdObj is not string cachedUserId)
            {
                throw new UnauthorizedAccessException("Invalid or expired refresh token");
            }

            // Parse user ID
            if (!Guid.TryParse(cachedUserId, out var userId))
            {
                throw new UnauthorizedAccessException("Invalid refresh token data");
            }

            // Get user from database
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new UnauthorizedAccessException("User not found");
            }

            // Generate new tokens
            var newToken = GenerateJwtToken(user);
            var newRefreshToken = GenerateRefreshToken();

            // Remove old refresh token from cache
            _resetTokenCache.Remove($"refresh_{refreshToken}");

            // Store new refresh token in cache (24 hours expiry)
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromHours(24));
            
            _resetTokenCache.Set($"refresh_{newRefreshToken}", user.Id.ToString(), cacheEntryOptions);

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            return (newToken, newRefreshToken);
        }

        #region Helper Methods

        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["JwtSettings:Secret"]);
            
            // Get configurable expiry time
            var expiryMinutes = _configuration.GetValue<int>("JwtSettings:AccessTokenExpirationMinutes", 10);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.Username ?? string.Empty)
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _configuration["JwtSettings:Issuer"],
                Audience = _configuration["JwtSettings:Audience"]
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private string GenerateSecureToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        private string GenerateRefreshToken() => GenerateSecureToken();

        private string CreatePasswordHash(string password)
        {
            using var hmac = new HMACSHA512();
            string salt = Convert.ToBase64String(hmac.Key);
            string hash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
            return $"{salt}{SALT_SEPARATOR}{hash}";
        }

        private bool VerifyPasswordHash(string password, string storedHashWithSalt)
        {
            // Split the stored value to extract salt and hash
            var parts = storedHashWithSalt.Split(SALT_SEPARATOR);
            if (parts.Length != 2)
                return false;

            string storedSalt = parts[0];
            string storedHash = parts[1];

            byte[] saltBytes;
            try
            {
                saltBytes = Convert.FromBase64String(storedSalt);
            }
            catch
            {
                return false;
            }

            using var hmac = new HMACSHA512(saltBytes);
            var computedHash = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(password)));
            return computedHash == storedHash;
        }

        private string GenerateResetToken() => GenerateSecureToken();

        #endregion

        #region Google OAuth Methods

        public async Task<string> GetGoogleAuthUrlAsync(string redirectUri)
        {
            var clientId = _configuration["Authentication:Google:ClientId"];
            
            if (string.IsNullOrEmpty(clientId))
            {
                throw new InvalidOperationException("Google OAuth Client ID is not configured");
            }

            if (string.IsNullOrEmpty(redirectUri))
            {
                throw new ArgumentException("Redirect URI cannot be null or empty", nameof(redirectUri));
            }

            // Validate redirect URI format
            if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
            {
                throw new ArgumentException("Invalid redirect URI format", nameof(redirectUri));
            }

            var authUrl = "https://accounts.google.com/o/oauth2/v2/auth";
            var scope = "openid profile email";

            var queryParams = new Dictionary<string, string>
            {
                { "client_id", clientId },
                { "redirect_uri", redirectUri },
                { "response_type", "code" },
                { "scope", scope },
                { "access_type", "offline" },
                { "prompt", "consent" }
            };

            var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
            return $"{authUrl}?{queryString}";
        }

        public async Task<(string Token, string RefreshToken)> AuthenticateGoogleUserAsync(string code, string redirectUri)
        {
            // Step 1: Exchange code for token
            var googleUser = await GetGoogleUserInfoAsync(code, redirectUri);
            // GetGoogleUserInfoAsync now throws exceptions instead of returning null
            // so this null check is no longer needed

            // Step 2: Find or create user
            var user = await _userService.GetUserByEmailAsync(googleUser.Email);
            if (user == null)
            {
                // Auto-detect currency from Google user's locale
                var defaultCurrency = CurrencyHelper.GetCurrencyFromLocale(googleUser.Locale);

                await _userService.CreateUserAsync(
                    googleUser.Email, 
                    googleUser.Name, 
                    CreatePasswordHash(Guid.NewGuid().ToString()), // Random password - user won't use it
                    defaultCurrency);

                user = await _userService.GetUserByEmailAsync(googleUser.Email);
                if (user == null)
                {
                    throw new InvalidOperationException("Failed to create user account");
                }

                // Mark user as email verified since Google already verified it
                user.IsEmailVerified = true;
                // Save Google ID
                user.ExternalId = googleUser.Id;
                user.ExternalProvider = "Google";
                await _userService.UpdateUser(user);
            }
            else if (string.IsNullOrEmpty(user.ExternalId))
            {
                // Link existing account with Google
                user.ExternalId = googleUser.Id;
                user.ExternalProvider = "Google";
                user.IsEmailVerified = true;
                await _userService.UpdateUser(user);
            }

            // Update last login
            user.LastLogin = DateTimeOffset.UtcNow;
            await _userService.UpdateUser(user);

            // Generate tokens
            var token = GenerateJwtToken(user);
            var refreshToken = GenerateRefreshToken();

            // Store refresh token in cache (24 hours expiry)  
            var cacheEntryOptions = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromHours(24));
            
            _resetTokenCache.Set($"refresh_{refreshToken}", user.Id.ToString(), cacheEntryOptions);

            return (token, refreshToken);
        }

        public async Task<bool> LinkGoogleAccountAsync(Guid userId, string code, string redirectUri)
        {
            var user = await _userService.GetUserByIdAsync(userId);
            if (user == null)
            {
                throw new ArgumentException("User not found");
            }

            // Get Google user info
            var googleUser = await GetGoogleUserInfoAsync(code, redirectUri);
            // GetGoogleUserInfoAsync now throws exceptions instead of returning null

            // Check if another account is already linked to this Google account
            var existingUser = await _userService.GetUserByExternalIdAsync(googleUser.Id, "Google");
            if (existingUser != null && existingUser.Id != userId)
            {
                throw new InvalidOperationException("This Google account is already linked to another user");
            }

            // Link the Google account
            user.ExternalId = googleUser.Id;
            user.ExternalProvider = "Google";
            
            // If email isn't verified, mark it as verified now
            if (!user.IsEmailVerified)
            {
                user.IsEmailVerified = true;
            }

            await _userService.UpdateUser(user);
            return true;
        }

        private async Task<GoogleUserInfo> GetGoogleUserInfoAsync(string code, string redirectUri)
        {
            var clientId = _configuration["Authentication:Google:ClientId"];
            var clientSecret = _configuration["Authentication:Google:ClientSecret"];

            if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret))
            {
                throw new InvalidOperationException("Google OAuth credentials are not configured properly");
            }

            try
            {
                // Step 1: Exchange authorization code for tokens
                var tokenEndpoint = "https://oauth2.googleapis.com/token";

                using var httpClient = _httpClientFactory.CreateClient();
                
                var tokenRequest = new Dictionary<string, string>
                {
                    { "client_id", clientId },
                    { "client_secret", clientSecret },
                    { "code", code },
                    { "redirect_uri", redirectUri },
                    { "grant_type", "authorization_code" }
                };

                var tokenResponse = await httpClient.PostAsync(
                    tokenEndpoint,
                    new FormUrlEncodedContent(tokenRequest)
                );

                if (!tokenResponse.IsSuccessStatusCode)
                {
                    var errorContent = await tokenResponse.Content.ReadAsStringAsync();
                    throw new InvalidOperationException($"Failed to exchange Google authorization code: {tokenResponse.StatusCode} - {errorContent}");
                }

                var tokenContent = await tokenResponse.Content.ReadFromJsonAsync<JsonElement>();
                
                if (!tokenContent.TryGetProperty("access_token", out var accessTokenProperty))
                {
                    throw new InvalidOperationException("Google token response missing access_token");
                }

                var accessToken = accessTokenProperty.GetString();
                if (string.IsNullOrEmpty(accessToken))
                {
                    throw new InvalidOperationException("Google access token is empty");
                }

                // Step 2: Get user information with the access token
                var userInfoEndpoint = "https://www.googleapis.com/oauth2/v3/userinfo";
                httpClient.DefaultRequestHeaders.Authorization = 
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
                
                var userInfoResponse = await httpClient.GetAsync(userInfoEndpoint);
                
                if (!userInfoResponse.IsSuccessStatusCode)
                {
                    var errorContent = await userInfoResponse.Content.ReadAsStringAsync();
                    throw new InvalidOperationException($"Failed to get Google user info: {userInfoResponse.StatusCode} - {errorContent}");
                }

                var userInfo = await userInfoResponse.Content.ReadFromJsonAsync<GoogleUserInfo>();
                
                if (userInfo == null || string.IsNullOrEmpty(userInfo.Email))
                {
                    throw new InvalidOperationException("Invalid Google user info received");
                }

                return userInfo;
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException($"Network error while communicating with Google: {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new InvalidOperationException($"Timeout while communicating with Google: {ex.Message}", ex);
            }
        }

        #endregion
    }

    public class GoogleUserInfo
    {
        [JsonPropertyName("sub")]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("given_name")]
        public string GivenName { get; set; } = string.Empty;
        
        [JsonPropertyName("family_name")]
        public string FamilyName { get; set; } = string.Empty;
        
        [JsonPropertyName("picture")]
        public string Picture { get; set; } = string.Empty;
        
        [JsonPropertyName("locale")]
        public string Locale { get; set; } = string.Empty;
    }

    public static class CurrencyHelper
    {
        private static readonly Dictionary<string, Data.Enums.CurrencyCode> LocaleToCurrency = new()
        {
            // English locales
            { "en-US", Data.Enums.CurrencyCode.USD },
            { "en-CA", Data.Enums.CurrencyCode.CAD },
            { "en-GB", Data.Enums.CurrencyCode.GBP },
            { "en-AU", Data.Enums.CurrencyCode.AUD },
            { "en-NZ", Data.Enums.CurrencyCode.NZD },
            { "en-IN", Data.Enums.CurrencyCode.INR },
            { "en-SG", Data.Enums.CurrencyCode.SGD },
            { "en-HK", Data.Enums.CurrencyCode.HKD },
            { "en-ZA", Data.Enums.CurrencyCode.ZAR },
            
            // European locales
            { "de", Data.Enums.CurrencyCode.EUR },
            { "de-DE", Data.Enums.CurrencyCode.EUR },
            { "fr", Data.Enums.CurrencyCode.EUR },
            { "fr-FR", Data.Enums.CurrencyCode.EUR },
            { "es", Data.Enums.CurrencyCode.EUR },
            { "es-ES", Data.Enums.CurrencyCode.EUR },
            { "it", Data.Enums.CurrencyCode.EUR },
            { "it-IT", Data.Enums.CurrencyCode.EUR },
            { "pt", Data.Enums.CurrencyCode.EUR },
            { "pt-PT", Data.Enums.CurrencyCode.EUR },
            { "nl", Data.Enums.CurrencyCode.EUR },
            { "nl-NL", Data.Enums.CurrencyCode.EUR },
            
            // Other European countries
            { "pl", Data.Enums.CurrencyCode.PLN },
            { "pl-PL", Data.Enums.CurrencyCode.PLN },
            { "ru", Data.Enums.CurrencyCode.RUB },
            { "ru-RU", Data.Enums.CurrencyCode.RUB },
            { "sv", Data.Enums.CurrencyCode.SEK },
            { "sv-SE", Data.Enums.CurrencyCode.SEK },
            { "no", Data.Enums.CurrencyCode.NOK },
            { "no-NO", Data.Enums.CurrencyCode.NOK },
            { "da", Data.Enums.CurrencyCode.DKK },
            { "da-DK", Data.Enums.CurrencyCode.DKK },
            { "fi", Data.Enums.CurrencyCode.EUR },
            { "fi-FI", Data.Enums.CurrencyCode.EUR },
            { "cs", Data.Enums.CurrencyCode.CZK },
            { "cs-CZ", Data.Enums.CurrencyCode.CZK },
            { "hu", Data.Enums.CurrencyCode.HUF },
            { "hu-HU", Data.Enums.CurrencyCode.HUF },
            { "tr", Data.Enums.CurrencyCode.TRY },
            { "tr-TR", Data.Enums.CurrencyCode.TRY },
            { "ch", Data.Enums.CurrencyCode.CHF },
            { "de-CH", Data.Enums.CurrencyCode.CHF },
            { "fr-CH", Data.Enums.CurrencyCode.CHF },
            
            // Asian locales
            { "ja", Data.Enums.CurrencyCode.JPY },
            { "ja-JP", Data.Enums.CurrencyCode.JPY },
            { "ko", Data.Enums.CurrencyCode.KRW },
            { "ko-KR", Data.Enums.CurrencyCode.KRW },
            { "zh", Data.Enums.CurrencyCode.CNY },
            { "zh-CN", Data.Enums.CurrencyCode.CNY },
            { "zh-HK", Data.Enums.CurrencyCode.HKD },
            { "zh-TW", Data.Enums.CurrencyCode.TWD },
            { "hi", Data.Enums.CurrencyCode.INR },
            { "hi-IN", Data.Enums.CurrencyCode.INR },
            { "th", Data.Enums.CurrencyCode.THB },
            { "th-TH", Data.Enums.CurrencyCode.THB },
            { "vi", Data.Enums.CurrencyCode.VND },
            { "vi-VN", Data.Enums.CurrencyCode.VND },
            { "id", Data.Enums.CurrencyCode.IDR },
            { "id-ID", Data.Enums.CurrencyCode.IDR },
            { "ms", Data.Enums.CurrencyCode.MYR },
            { "ms-MY", Data.Enums.CurrencyCode.MYR },
            { "fil", Data.Enums.CurrencyCode.PHP },
            { "fil-PH", Data.Enums.CurrencyCode.PHP },
            
            // Latin American locales
            { "es-MX", Data.Enums.CurrencyCode.MXN },
            { "es-AR", Data.Enums.CurrencyCode.ARS },
            { "es-CO", Data.Enums.CurrencyCode.COP },
            { "es-CL", Data.Enums.CurrencyCode.CLP },
            { "es-PE", Data.Enums.CurrencyCode.PEN },
            { "pt-BR", Data.Enums.CurrencyCode.BRL },
            
            // Middle East and Africa
            { "ar", Data.Enums.CurrencyCode.SAR },
            { "ar-SA", Data.Enums.CurrencyCode.SAR },
            { "ar-AE", Data.Enums.CurrencyCode.AED },
            { "ar-EG", Data.Enums.CurrencyCode.EGP },
            { "he", Data.Enums.CurrencyCode.ILS },
            { "he-IL", Data.Enums.CurrencyCode.ILS },
        };

        private static readonly Dictionary<string, Data.Enums.CurrencyCode> CountryToCurrency = new()
        {
            { "US", Data.Enums.CurrencyCode.USD },
            { "CA", Data.Enums.CurrencyCode.CAD },
            { "GB", Data.Enums.CurrencyCode.GBP },
            { "AU", Data.Enums.CurrencyCode.AUD },
            { "NZ", Data.Enums.CurrencyCode.NZD },
            { "IN", Data.Enums.CurrencyCode.INR },
            { "SG", Data.Enums.CurrencyCode.SGD },
            { "HK", Data.Enums.CurrencyCode.HKD },
            { "ZA", Data.Enums.CurrencyCode.ZAR },
            
            // European countries using EUR
            { "DE", Data.Enums.CurrencyCode.EUR },
            { "FR", Data.Enums.CurrencyCode.EUR },
            { "ES", Data.Enums.CurrencyCode.EUR },
            { "IT", Data.Enums.CurrencyCode.EUR },
            { "PT", Data.Enums.CurrencyCode.EUR },
            { "NL", Data.Enums.CurrencyCode.EUR },
            { "AT", Data.Enums.CurrencyCode.EUR },
            { "BE", Data.Enums.CurrencyCode.EUR },
            { "FI", Data.Enums.CurrencyCode.EUR },
            { "IE", Data.Enums.CurrencyCode.EUR },
            { "LU", Data.Enums.CurrencyCode.EUR },
            { "MT", Data.Enums.CurrencyCode.EUR },
            { "CY", Data.Enums.CurrencyCode.EUR },
            { "SK", Data.Enums.CurrencyCode.EUR },
            { "SI", Data.Enums.CurrencyCode.EUR },
            { "EE", Data.Enums.CurrencyCode.EUR },
            { "LV", Data.Enums.CurrencyCode.EUR },
            { "LT", Data.Enums.CurrencyCode.EUR },
            { "GR", Data.Enums.CurrencyCode.EUR },
            
            // Other European countries
            { "PL", Data.Enums.CurrencyCode.PLN },
            { "RU", Data.Enums.CurrencyCode.RUB },
            { "SE", Data.Enums.CurrencyCode.SEK },
            { "NO", Data.Enums.CurrencyCode.NOK },
            { "DK", Data.Enums.CurrencyCode.DKK },
            { "CZ", Data.Enums.CurrencyCode.CZK },
            { "HU", Data.Enums.CurrencyCode.HUF },
            { "TR", Data.Enums.CurrencyCode.TRY },
            { "CH", Data.Enums.CurrencyCode.CHF },
            
            // Asian countries
            { "JP", Data.Enums.CurrencyCode.JPY },
            { "KR", Data.Enums.CurrencyCode.KRW },
            { "CN", Data.Enums.CurrencyCode.CNY },
            { "TW", Data.Enums.CurrencyCode.TWD },
            { "TH", Data.Enums.CurrencyCode.THB },
            { "VN", Data.Enums.CurrencyCode.VND },
            { "ID", Data.Enums.CurrencyCode.IDR },
            { "MY", Data.Enums.CurrencyCode.MYR },
            { "PH", Data.Enums.CurrencyCode.PHP },
            
            // Latin American countries
            { "MX", Data.Enums.CurrencyCode.MXN },
            { "AR", Data.Enums.CurrencyCode.ARS },
            { "CO", Data.Enums.CurrencyCode.COP },
            { "CL", Data.Enums.CurrencyCode.CLP },
            { "PE", Data.Enums.CurrencyCode.PEN },
            { "BR", Data.Enums.CurrencyCode.BRL },
            
            // Middle East and Africa
            { "SA", Data.Enums.CurrencyCode.SAR },
            { "AE", Data.Enums.CurrencyCode.AED },
            { "EG", Data.Enums.CurrencyCode.EGP },
            { "IL", Data.Enums.CurrencyCode.ILS },
        };

        public static Data.Enums.CurrencyCode GetCurrencyFromLocale(string locale)
        {
            if (string.IsNullOrEmpty(locale))
                return Data.Enums.CurrencyCode.USD;

            // Try exact locale match first
            if (LocaleToCurrency.TryGetValue(locale, out var currency))
                return currency;

            // Try language-only match (e.g., "en" from "en-US")
            var languagePart = locale.Split('-')[0];
            if (LocaleToCurrency.TryGetValue(languagePart, out currency))
                return currency;

            // Try country-only match (e.g., "US" from "en-US")
            if (locale.Contains('-'))
            {
                var countryPart = locale.Split('-')[1].ToUpper();
                if (CountryToCurrency.TryGetValue(countryPart, out currency))
                    return currency;
            }

            // Default to USD if no match found
            return Data.Enums.CurrencyCode.USD;
        }
    }
}