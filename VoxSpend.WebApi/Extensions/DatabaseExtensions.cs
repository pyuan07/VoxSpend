using Microsoft.EntityFrameworkCore;
using System.Reflection;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Mapping;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.WebApi.Services;

namespace VoxSpend.WebApi.Extensions;

public static class DatabaseExtensions
{
    public static IServiceCollection AddVoxSpendDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    npgsqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorCodesToAdd: null);
                    npgsqlOptions.CommandTimeout(120);
                }));

        return services;
    }

    public static IServiceCollection AddVoxSpendCaching(
        this IServiceCollection services)
    {
        services.AddMemoryCache(options =>
        {
            options.SizeLimit = 1024;
            options.TrackStatistics = true;
            options.CompactionPercentage = 0.25;
        });

        services.AddSingleton<ICacheService, MemoryCacheService>();
        services.AddSingleton<IRateLimitMonitoringService, RateLimitMonitoringService>();

        return services;
    }

    public static IServiceCollection AddVoxSpendAutoMapper(
        this IServiceCollection services)
    {
        // All mapping profiles live in VoxSpend.Core — one AddMaps call registers them all
        services.AddAutoMapper(config =>
        {
            config.AddMaps(Assembly.GetAssembly(typeof(TransactionMappingProfile)));
        });

        return services;
    }
}
