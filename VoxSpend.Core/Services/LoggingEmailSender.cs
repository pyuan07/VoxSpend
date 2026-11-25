using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VoxSpend.Core.Interfaces;

namespace VoxSpend.Core.Services
{
    /// <summary>
    /// Placeholder email sender used until a real provider is configured.
    /// In Development it logs the full message so links (e.g. password reset) can be tested locally.
    /// Elsewhere it logs only that the email was not sent: message bodies contain live tokens
    /// and must never be written to production logs.
    /// </summary>
    public class LoggingEmailSender : IEmailSender
    {
        private readonly ILogger<LoggingEmailSender> _logger;
        private readonly IHostEnvironment _environment;

        public LoggingEmailSender(ILogger<LoggingEmailSender> logger, IHostEnvironment environment)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        }

        public Task SendAsync(string toEmail, string subject, string htmlBody)
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogInformation("[DEV EMAIL] To: {To} | Subject: {Subject}\n{Body}", toEmail, subject, htmlBody);
            }
            else
            {
                _logger.LogWarning("No email provider configured; email '{Subject}' was NOT sent. Register a real IEmailSender.", subject);
            }

            return Task.CompletedTask;
        }
    }
}
