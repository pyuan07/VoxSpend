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
                    var configuredOrigins = new[]
                    {
                        configuration["FRONTEND_URL"] ?? "https://voxspend.vercel.app",
                        "https://voxspend-demo.vercel.app"
                    };

                    policy
                        .SetIsOriginAllowed(origin =>
                        {
                            if (configuredOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                                return true;

                            if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                            {
                                return uri.Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase)
                                    || uri.Host.Equals("vercel.app", StringComparison.OrdinalIgnoreCase);
                            }

                            return false;
                        })
                        .AllowAnyMethod()
                        .AllowAnyHeader()
                        .AllowCredentials();
                }
            });
        });

        return services;
    }
}
