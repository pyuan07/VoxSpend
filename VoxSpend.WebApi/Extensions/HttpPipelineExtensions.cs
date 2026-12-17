using Microsoft.AspNetCore.HttpOverrides;

namespace VoxSpend.WebApi.Extensions;

/// <summary>
/// Small pieces of the HTTP pipeline that <c>Program.cs</c> composes: forwarded headers, security headers on every
/// response, and the bare-token Authorization fix-up.
/// </summary>
public static class HttpPipelineExtensions
{
    /// <summary>
    /// Trust X-Forwarded-For / X-Forwarded-Proto from the single reverse-proxy hop in front of Kestrel (Azure App Service).
    /// With <c>ForwardLimit = 1</c> only the right-most address is used: the one that hop appended, which a client cannot forge.
    /// </summary>
    public static IServiceCollection AddVoxSpendForwardedHeaders(this IServiceCollection services) =>
        services.Configure<ForwardedHeadersOptions>(ConfigureForwardedHeaders);

    public static void ConfigureForwardedHeaders(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }

    /// <summary>nosniff / DENY / no-referrer on every response; API responses (personal financial data) are never cached.</summary>
    public static IApplicationBuilder UseVoxSpendSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            ApplySecurityHeaders(context);
            await next();
        });

    public static void ApplySecurityHeaders(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            headers.CacheControl = "no-store";
            headers.Pragma = "no-cache";
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }
    }

    /// <summary>Adds the "Bearer " scheme when a client sends a bare token; a header that names any scheme is left alone.</summary>
    public static IApplicationBuilder UseBearerPrefixForBareTokens(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            NormalizeAuthorizationHeader(context.Request);
            await next();
        });

    public static void NormalizeAuthorizationHeader(HttpRequest request)
    {
        var authHeader = request.Headers.Authorization.FirstOrDefault()?.Trim();
        if (!string.IsNullOrEmpty(authHeader) && !authHeader.Contains(' '))
        {
            request.Headers.Authorization = $"Bearer {authHeader}";
        }
    }
}
