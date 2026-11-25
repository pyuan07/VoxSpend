using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Sends email through the SendGrid v3 Mail Send API.
    /// Configuration: Email:SendGrid:ApiKey, Email:FromAddress (a verified sender), Email:FromName.
    /// Failures are logged rather than thrown so callers such as forgot-password behave the same
    /// whether or not the address exists (no account enumeration through error responses).
    /// </summary>
    public class SendGridEmailSender : IEmailSender
    {
        public const string ApiKeySetting = "Email:SendGrid:ApiKey";
        private const string Endpoint = "https://api.sendgrid.com/v3/mail/send";

        private readonly HttpClient _httpClient;
        private readonly ILogger<SendGridEmailSender> _logger;
        private readonly string _apiKey;
        private readonly string _fromAddress;
        private readonly string _fromName;

        public SendGridEmailSender(HttpClient httpClient, IConfiguration configuration, ILogger<SendGridEmailSender> logger)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            ArgumentNullException.ThrowIfNull(configuration);

            _apiKey = NullIfBlank(configuration[ApiKeySetting])
                      ?? throw new InvalidOperationException($"{ApiKeySetting} is not configured.");
            _fromAddress = NullIfBlank(configuration["Email:FromAddress"])
                           ?? throw new InvalidOperationException("Email:FromAddress is not configured (must be a SendGrid-verified sender).");
            _fromName = NullIfBlank(configuration["Email:FromName"]) ?? "VoxSpend";
        }

        private static string? NullIfBlank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

        public async Task SendAsync(string toEmail, string subject, string htmlBody)
        {
            var payload = new
            {
                personalizations = new[] { new { to = new[] { new { email = toEmail } } } },
                from = new { email = _fromAddress, name = _fromName },
                subject,
                content = new[] { new { type = "text/html", value = htmlBody } }
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = JsonContent.Create(payload)
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);

            try
            {
                using var response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    var detail = await response.Content.ReadAsStringAsync();
                    _logger.LogError("SendGrid rejected email '{Subject}': {Status} {Detail}",
                        subject, (int)response.StatusCode, detail);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogError(ex, "SendGrid request failed for email '{Subject}'", subject);
            }
        }
    }
}
