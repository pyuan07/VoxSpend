using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Configuration;
using VoxSpend.Core.Constants;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Service for validating OAuth redirect URIs to prevent open redirect attacks
    /// </summary>
    public interface IUriValidationService
    {
        /// <summary>
        /// Validates if a redirect URI is safe and allowed
        /// </summary>
        /// <param name="redirectUri">The URI to validate</param>
        /// <param name="provider">OAuth provider name for context</param>
        /// <returns>True if URI is valid and safe, false otherwise</returns>
        bool IsValidRedirectUri(string redirectUri, string provider = "");
    }

    /// <summary>
    /// Implementation of URI validation service with configurable whitelists
    /// </summary>
    public class UriValidationService : IUriValidationService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<UriValidationService> _logger;
        private readonly HashSet<string> _allowedHosts;
        private readonly HashSet<string> _allowedSchemes;

        public UriValidationService(IConfiguration configuration, ILogger<UriValidationService> logger)
        {
            _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Initialize allowed hosts from configuration
            _allowedHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var configuredHosts = _configuration.GetSection("OAuth:AllowedRedirectHosts").Get<string[]>();
            if (configuredHosts != null)
            {
                foreach (var host in configuredHosts)
                {
                    if (ConfigurationPlaceholder.IsUsable(host))
                    {
                        _allowedHosts.Add(host.Trim());
                    }
                }
            }

            var environment = _configuration["ASPNETCORE_ENVIRONMENT"];
            var isDevelopment = string.Equals(environment, "Development", StringComparison.OrdinalIgnoreCase);

            // Fall back to localhost in Development or FRONTEND_URL host in non-Development
            if (_allowedHosts.Count == 0)
            {
                if (isDevelopment)
                {
                    _allowedHosts.Add("localhost");
                    _allowedHosts.Add("127.0.0.1");
                }
                else
                {
                    var frontendUrl = ConfigurationPlaceholder.UsableOrNull(
                        _configuration["App:FrontendUrl"] ?? _configuration["FRONTEND_URL"]);
                    if (frontendUrl != null && Uri.TryCreate(frontendUrl, UriKind.Absolute, out var frontendUri))
                    {
                        _allowedHosts.Add(frontendUri.Host);
                    }
                    else
                    {
                        _logger.LogWarning("No OAuth redirect hosts configured. Set OAuth:AllowedRedirectHosts or FRONTEND_URL in production.");
                    }
                }
            }

            // Initialize allowed schemes
            _allowedSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "https", "http" };
            
            // Only allow HTTP for localhost in development
            if (!isDevelopment)
            {
                _allowedSchemes.Remove("http");
                _logger.LogInformation("Production environment detected - HTTP redirects disabled");
            }
        }

        public bool IsValidRedirectUri(string redirectUri, string provider = "")
        {
            if (string.IsNullOrWhiteSpace(redirectUri))
            {
                _logger.LogWarning("OAuth redirect validation failed: Empty or null URI for provider {Provider}", provider);
                return false;
            }

            try
            {
                if (!Uri.TryCreate(redirectUri, UriKind.Absolute, out var uri))
                {
                    _logger.LogWarning("OAuth redirect validation failed: Invalid URI format '{RedirectUri}' for provider {Provider}", 
                        redirectUri, provider);
                    return false;
                }

                // Validate scheme
                if (!_allowedSchemes.Contains(uri.Scheme))
                {
                    _logger.LogWarning("OAuth redirect validation failed: Disallowed scheme '{Scheme}' in URI '{RedirectUri}' for provider {Provider}", 
                        uri.Scheme, redirectUri, provider);
                    return false;
                }

                // Validate host
                if (!IsAllowedHost(uri.Host))
                {
                    _logger.LogWarning("OAuth redirect validation failed: Disallowed host '{Host}' in URI '{RedirectUri}' for provider {Provider}", 
                        uri.Host, redirectUri, provider);
                    return false;
                }

                // Additional security checks
                if (HasSuspiciousPatterns(uri))
                {
                    _logger.LogWarning("OAuth redirect validation failed: Suspicious patterns detected in URI '{RedirectUri}' for provider {Provider}", 
                        redirectUri, provider);
                    return false;
                }

                // Validate port (if specified)
                if (uri.Port != -1 && !IsAllowedPort(uri))
                {
                    _logger.LogWarning("OAuth redirect validation failed: Disallowed port '{Port}' in URI '{RedirectUri}' for provider {Provider}", 
                        uri.Port, redirectUri, provider);
                    return false;
                }

                _logger.LogDebug("OAuth redirect URI validation successful: '{RedirectUri}' for provider {Provider}", 
                    redirectUri, provider);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OAuth redirect validation failed with exception for URI '{RedirectUri}' and provider {Provider}", 
                    redirectUri, provider);
                return false;
            }
        }

        private bool IsAllowedHost(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
                return false;

            // Check exact match
            if (_allowedHosts.Contains(host))
                return true;

            // Check for wildcard subdomain matches (e.g., *.pages.dev)
            foreach (var allowedHost in _allowedHosts)
            {
                if (allowedHost.StartsWith("*."))
                {
                    var domain = allowedHost.Substring(2);
                    if (host.EndsWith($".{domain}", StringComparison.OrdinalIgnoreCase) || 
                        string.Equals(host, domain, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasSuspiciousPatterns(Uri uri)
        {
            // Only inspect what follows the authority. The scheme is already restricted to http/https,
            // and checking the whole URI matched the "//" in every "https://..." (rejecting all redirects).
            var tail = uri.GetComponents(UriComponents.PathAndQuery | UriComponents.Fragment, UriFormat.UriEscaped)
                .ToLowerInvariant();
            return SecurityConstants.SuspiciousUriPatterns.Any(pattern => tail.Contains(pattern));
        }

        private static bool IsAllowedPort(Uri uri)
        {
            // Allow standard HTTP/HTTPS ports
            if (SecurityConstants.StandardPorts.Contains(uri.Port) &&
                ((uri.Port == 80 && uri.Scheme == "http") || (uri.Port == 443 && uri.Scheme == "https")))
                return true;
            
            // Allow common development ports for localhost
            if (IsLocalhost(uri.Host))
                return SecurityConstants.AllowedDevPorts.Contains(uri.Port);

            return false;
        }

        private static bool IsLocalhost(string host)
        {
            return string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(host, "127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(host, "::1", StringComparison.OrdinalIgnoreCase);
        }
    }
}