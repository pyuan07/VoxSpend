using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using VoxSpend.WebApi.Extensions;
using VoxSpend.WebApi.Middleware;

namespace VoxSpend.Tests.Unit.Infrastructure;

/// <summary>Scenario: every response carries the security headers, API data is never cached, and errors keep CORS headers.</summary>
[TestFixture]
public class HttpPipelineTests
{
    /// <summary>Runs <paramref name="configure"/> then a terminal step that records the request and writes nothing.</summary>
    private static async Task<HttpContext> RunAsync(Action<IApplicationBuilder> configure, HttpContext context, RequestDelegate? terminal = null)
    {
        var app = new ApplicationBuilder(new ServiceCollection().BuildServiceProvider());
        configure(app);
        app.Run(terminal ?? (_ => Task.CompletedTask));
        await app.Build()(context);
        return context;
    }

    private static DefaultHttpContext Request(string path, string? authorization = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        if (authorization != null)
            context.Request.Headers.Authorization = authorization;
        context.Response.Body = new MemoryStream();
        return context;
    }

    [Test]
    public async Task SecurityHeaders_ApiResponse_IsNeverCached()
    {
        var context = await RunAsync(app => app.UseVoxSpendSecurityHeaders(), Request("/api/transactions"));

        var headers = context.Response.Headers;
        headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        headers.XFrameOptions.ToString().Should().Be("DENY");
        headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        headers.CacheControl.ToString().Should().Be("no-store");
        headers.Pragma.ToString().Should().Be("no-cache");
        headers["Content-Security-Policy"].ToString().Should().Be("default-src 'none'; frame-ancestors 'none'");
    }

    [Test]
    public async Task SecurityHeaders_StaticFile_KeepsItsOwnCaching()
    {
        var context = await RunAsync(app => app.UseVoxSpendSecurityHeaders(), Request("/assets/app.js"));

        context.Response.Headers.XFrameOptions.ToString().Should().Be("DENY");
        context.Response.Headers.CacheControl.Should().BeEmpty();
        context.Response.Headers.Pragma.Should().BeEmpty();
    }

    [TestCase("abc.def.ghi", "Bearer abc.def.ghi")]
    [TestCase("  abc.def.ghi  ", "Bearer abc.def.ghi")]
    [TestCase("Bearer abc.def.ghi", "Bearer abc.def.ghi")]
    [TestCase("Basic dXNlcjpwYXNz", "Basic dXNlcjpwYXNz")]
    public async Task BareToken_GetsTheBearerScheme_OtherSchemesAreLeftAlone(string sent, string expected)
    {
        string? seen = null;
        await RunAsync(app => app.UseBearerPrefixForBareTokens(), Request("/api/user", sent),
            ctx => { seen = ctx.Request.Headers.Authorization; return Task.CompletedTask; });

        seen.Should().Be(expected);
    }

    [Test]
    public async Task NoAuthorizationHeader_StaysAbsent()
    {
        var context = await RunAsync(app => app.UseBearerPrefixForBareTokens(), Request("/api/user"));

        context.Request.Headers.ContainsKey("Authorization").Should().BeFalse();
    }

    [Test]
    public void ForwardedHeaders_TrustOnlyTheNearestProxyHop()
    {
        using var provider = new ServiceCollection().AddVoxSpendForwardedHeaders().BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;

        options.ForwardedHeaders.Should().Be(ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
        options.ForwardLimit.Should().Be(1);
        options.KnownProxies.Should().BeEmpty();
        options.KnownIPNetworks.Should().BeEmpty();
    }

    private static async Task<HttpContext> RunMiddlewareAsync(RequestDelegate next, HttpContext context, ILogger<ExceptionHandlingMiddleware>? logger = null)
    {
        var middleware = new ExceptionHandlingMiddleware(next, logger ?? NullLogger<ExceptionHandlingMiddleware>.Instance);
        await middleware.InvokeAsync(context);
        return context;
    }

    private static JsonElement Body(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return JsonDocument.Parse(context.Response.Body).RootElement;
    }

    [Test]
    public async Task UnexpectedError_Is500WithAGenericMessage_AndKeepsCorsHeaders()
    {
        var logger = new Mock<ILogger<ExceptionHandlingMiddleware>>();
        var context = Request("/api/transactions");

        await RunMiddlewareAsync(ctx =>
        {
            ctx.Response.Headers.AccessControlAllowOrigin = "https://voxspend.app";
            ctx.Response.Headers.Vary = "Origin";
            ctx.Response.Headers["X-Debug"] = "drop me";
            throw new NullReferenceException("secret detail");
        }, context, logger.Object);

        context.Response.StatusCode.Should().Be(500);
        context.Response.ContentType.Should().Be("application/json");
        context.Response.Headers.AccessControlAllowOrigin.ToString().Should().Be("https://voxspend.app");
        context.Response.Headers.Vary.ToString().Should().Be("Origin");
        context.Response.Headers.ContainsKey("X-Debug").Should().BeFalse();
        context.Response.Headers.XContentTypeOptions.ToString().Should().Be("nosniff");
        context.Response.Headers.XFrameOptions.ToString().Should().Be("DENY");
        context.Response.Headers["Referrer-Policy"].ToString().Should().Be("no-referrer");
        context.Response.Headers.CacheControl.ToString().Should().Be("no-store");
        context.Response.Headers["Content-Security-Policy"].ToString().Should().Be("default-src 'none'; frame-ancestors 'none'");
        Body(context).GetRawText().Should().NotContain("secret detail");
        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Test]
    public async Task ClientError_IsMappedWithItsMessage_AndLoggedAtDebugOnly()
    {
        var logger = new Mock<ILogger<ExceptionHandlingMiddleware>>();
        logger.Setup(l => l.IsEnabled(LogLevel.Debug)).Returns(true);
        var context = Request("/api/transactions");

        await RunMiddlewareAsync(_ => throw new ArgumentException("Amount must be positive"), context, logger.Object);

        context.Response.StatusCode.Should().Be(400);
        Body(context).GetProperty("message").GetString().Should().Be("Amount must be positive");
        logger.Verify(l => l.Log(LogLevel.Debug, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
        logger.Verify(l => l.Log(LogLevel.Error, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), It.IsAny<Exception?>(),
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Never);
    }

    [Test]
    public async Task ClientWentAway_NothingIsWrittenOrLogged()
    {
        using var aborted = new CancellationTokenSource();
        await aborted.CancelAsync();
        var context = Request("/api/transactions");
        context.RequestAborted = aborted.Token;
        var logger = new Mock<ILogger<ExceptionHandlingMiddleware>>();

        await RunMiddlewareAsync(_ => throw new OperationCanceledException(), context, logger.Object);

        context.Response.StatusCode.Should().Be(200);
        context.Response.Body.Length.Should().Be(0);
        logger.Invocations.Where(i => i.Method.Name == nameof(ILogger.Log)).Should().BeEmpty();
    }

    [Test]
    [NonParallelizable]
    public void NLogConfig_LoadsCleanly_DisablesAutoReload_AndSuppressesFilesInProduction()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "nlog.config");
        File.Exists(configPath).Should().BeTrue();

        var previousThrowSetting = NLog.LogManager.ThrowConfigExceptions;
        var previousEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        try
        {
            NLog.LogManager.ThrowConfigExceptions = true;
            var config = new NLog.Config.XmlLoggingConfiguration(configPath);
            config.AutoReload.Should().BeFalse();
            config.ConfiguredNamedTargets.Should().Contain(t => t.Name == "console");
            config.LoggingRules.Should().NotBeEmpty();

            var consoleRuleIndex = config.LoggingRules.ToList().FindIndex(r => r.Targets.Any(t => t.Name == "console"));
            var dropMicrosoftIndex = config.LoggingRules.ToList().FindIndex(r => r.LoggerNamePattern == "Microsoft.*" && r.Final);
            consoleRuleIndex.Should().BeGreaterThanOrEqualTo(0);
            dropMicrosoftIndex.Should().BeGreaterThan(consoleRuleIndex);

            var allFileRule = config.LoggingRules.Single(r => r.Targets.Any(t => t.Name == "allfile"));
            var filter = allFileRule.Filters.OfType<NLog.Filters.ConditionBasedFilter>().Single();
            filter.Action.Should().Be(NLog.Filters.FilterResult.Ignore);
            var logEvent = new NLog.LogEventInfo(NLog.LogLevel.Info, "VoxSpend.Test", "hello");

            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
            filter.Condition.Evaluate(logEvent).Should().Be(true);

            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
            filter.Condition.Evaluate(logEvent).Should().Be(false);
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", previousEnv);
            NLog.LogManager.ThrowConfigExceptions = previousThrowSetting;
        }
    }
}
