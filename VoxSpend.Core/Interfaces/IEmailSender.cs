namespace VoxSpend.Core.Interfaces
{
    /// <summary>
    /// Sends transactional email (password reset, verification).
    /// Swap the registered implementation to plug in a real provider (Resend, SendGrid, Azure Communication Services).
    /// </summary>
    public interface IEmailSender
    {
        Task SendAsync(string toEmail, string subject, string htmlBody);
    }
}
