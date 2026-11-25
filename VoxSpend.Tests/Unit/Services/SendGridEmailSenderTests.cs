using System.Net;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class SendGridEmailSenderTests
{
    private sealed class CapturingHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }

        public CapturingHandler(HttpStatusCode status) => _status = status;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content == null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(_status) { Content = new StringContent("{\"errors\":[{\"message\":\"bad\"}]}") };
        }
    }

    private static IConfiguration Config(string? fromAddress = "noreply@voxspend.app") =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:SendGrid:ApiKey"] = "SG.test-key",
                ["Email:FromAddress"] = fromAddress,
                ["Email:FromName"] = "VoxSpend"
            })
            .Build();

    [Test]
    public async Task SendAsync_PostsV3MailSendPayloadWithBearerKey()
    {
        var handler = new CapturingHandler(HttpStatusCode.Accepted);
        var sender = new SendGridEmailSender(new HttpClient(handler), Config(), NullLogger<SendGridEmailSender>.Instance);

        await sender.SendAsync("user@example.com", "Reset your VoxSpend password", "<p>link</p>");

        handler.Request!.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri!.ToString().Should().Be("https://api.sendgrid.com/v3/mail/send");
        handler.Request.Headers.Authorization!.ToString().Should().Be("Bearer SG.test-key");

        using var json = JsonDocument.Parse(handler.Body!);
        var root = json.RootElement;
        root.GetProperty("personalizations")[0].GetProperty("to")[0].GetProperty("email").GetString().Should().Be("user@example.com");
        root.GetProperty("from").GetProperty("email").GetString().Should().Be("noreply@voxspend.app");
        root.GetProperty("subject").GetString().Should().Be("Reset your VoxSpend password");
        root.GetProperty("content")[0].GetProperty("type").GetString().Should().Be("text/html");
        root.GetProperty("content")[0].GetProperty("value").GetString().Should().Be("<p>link</p>");
    }

    [Test]
    public async Task SendAsync_WhenSendGridRejects_LogsInsteadOfThrowing()
    {
        var handler = new CapturingHandler(HttpStatusCode.Unauthorized);
        var sender = new SendGridEmailSender(new HttpClient(handler), Config(), NullLogger<SendGridEmailSender>.Instance);

        var act = () => sender.SendAsync("user@example.com", "s", "b");

        await act.Should().NotThrowAsync();
    }

    [Test]
    public void Constructor_WithBlankFromAddress_Throws()
    {
        var act = () => new SendGridEmailSender(new HttpClient(), Config(fromAddress: ""), NullLogger<SendGridEmailSender>.Instance);

        act.Should().Throw<InvalidOperationException>().WithMessage("*Email:FromAddress*");
    }
}
