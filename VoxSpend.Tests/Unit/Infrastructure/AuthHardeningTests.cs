using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;
using VoxSpend.WebApi.Extensions;
using VoxSpend.WebApi.Infrastructure;

namespace VoxSpend.Tests.Unit.Infrastructure;

[TestFixture]
public class AuthHardeningTests
{
    private static ActionExecutingContext ContextWithHeaders(params (string Name, string Value)[] headers)
    {
        var http = new DefaultHttpContext();
        foreach (var (name, value) in headers) http.Request.Headers[name] = value;
        var action = new ActionContext(http, new RouteData(), new ActionDescriptor());
        return new ActionExecutingContext(action, new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());
    }

    [Test]
    public void RequireClientHeader_Missing_ShortCircuitsWith400()
    {
        var context = ContextWithHeaders();

        new RequireClientHeaderAttribute().OnActionExecuting(context);

        context.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Test]
    public void RequireClientHeader_Present_LetsTheRequestThrough()
    {
        var context = ContextWithHeaders(("X-VoxSpend-Client", "web"));

        new RequireClientHeaderAttribute().OnActionExecuting(context);

        context.Result.Should().BeNull();
    }

    private static IConfiguration Config(string? frontendUrl) => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=db;Database=voxspend",
            ["JwtSettings:Secret"] = new string('k', 40),
            ["FRONTEND_URL"] = frontendUrl
        })
        .Build();

    private static IHostEnvironment Env(string name) => Mock.Of<IHostEnvironment>(e => e.EnvironmentName == name);

    [TestCase(null)]
    [TestCase("${FRONTEND_URL}")]
    [TestCase("http://voxspend.vercel.app")]
    [TestCase("voxspend.vercel.app")]
    public void Production_WithoutAnHttpsFrontendUrl_FailsAtStartup(string? frontendUrl)
    {
        var act = () => Config(frontendUrl).ValidateVoxSpendConfiguration(Env(Environments.Production));

        act.Should().Throw<InvalidOperationException>().WithMessage("*FRONTEND_URL*");
    }

    [Test]
    public void Production_WithHttpsFrontendUrl_Starts()
    {
        var act = () => Config("https://voxspend.vercel.app").ValidateVoxSpendConfiguration(Env(Environments.Production));

        act.Should().NotThrow();
    }

    [Test]
    public void Development_FrontendUrlIsOptional()
    {
        var act = () => Config(null).ValidateVoxSpendConfiguration(Env(Environments.Development));

        act.Should().NotThrow();
    }
}
