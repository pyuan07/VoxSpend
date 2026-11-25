namespace VoxSpend.WebApi.Extensions;

public static class CorsExtensions
{
    private static readonly string[] DefaultProductionOrigins =
    {
        "https://voxspend.vercel.app",
        "https://voxspend-demo.vercel.app"
    };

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
                    // Explicit allow-list only. Wildcards such as *.vercel.app must never be combined
                    // with AllowCredentials: any third party can deploy to that domain and send
                    // credentialed requests (e.g. to the refresh-token endpoint) on a user's behalf.
                    policy
                        .WithOrigins(GetProductionOrigins(configuration))
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials();
                }
            });
        });

        return services;
    }

    private static string[] GetProductionOrigins(IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        if (origins.Length == 0)
        {
            origins = DefaultProductionOrigins;
        }

        var frontendUrl = configuration["FRONTEND_URL"];
        if (!string.IsNullOrWhiteSpace(frontendUrl))
        {
            origins = origins.Append(frontendUrl).ToArray();
        }

        return origins
            .Select(o => o.Trim().TrimEnd('/'))
            .Where(o => o.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
