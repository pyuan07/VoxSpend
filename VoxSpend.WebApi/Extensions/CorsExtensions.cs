using VoxSpend.Core.Configuration;

namespace VoxSpend.WebApi.Extensions;

public static class CorsExtensions
{
    public static IServiceCollection AddVoxSpendCors(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("AllowVoxSpendClient", policy =>
            {
                if (environment.IsDevelopment())
                {
                    policy
                        .WithOrigins("http://localhost:5173", "https://localhost:5173")
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials();
                }
                else
                {
                    // Explicit allow-list only. Wildcards such as *.pages.dev must never be combined
                    // with AllowCredentials: any third party can deploy to that domain and send
                    // credentialed requests (e.g. to the refresh-token endpoint) on a user's behalf.
                    var origins = GetProductionOrigins(configuration);
                    if (origins.Length > 0)
                    {
                        policy
                            .WithOrigins(origins)
                            .AllowAnyMethod()
                            .AllowAnyHeader()
                            .AllowCredentials();
                    }
                }
            });
        });

        return services;
    }

    internal static string[] GetProductionOrigins(IConfiguration configuration)
    {
        var origins = (configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>())
            .Where(ConfigurationPlaceholder.IsUsable)
            .Select(NormalizeOrigin)
            .ToList();

        var frontendUrl = ConfigurationPlaceholder.UsableOrNull(
            configuration["App:FrontendUrl"] ?? configuration["FRONTEND_URL"]);
        if (frontendUrl != null)
        {
            origins.Add(NormalizeOrigin(frontendUrl));
        }

        return origins
            .Where(o => o.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string NormalizeOrigin(string value)
    {
        var trimmed = value.Trim().TrimEnd('/');
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri.GetLeftPart(UriPartial.Authority);
        }

        return trimmed;
    }
}
