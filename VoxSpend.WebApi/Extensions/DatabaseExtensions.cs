using Microsoft.EntityFrameworkCore;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data;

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

        return services;
    }

    public static async Task InitializeDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dbLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        try
        {
            var autoMigrate = configuration.GetValue<bool>("DatabaseSettings:AutoMigrate", false);

            if (autoMigrate)
            {
                dbLogger.LogInformation("AutoMigrate enabled - checking for pending migrations");
                var canConnect = await context.Database.CanConnectAsync();
                if (canConnect)
                {
                    var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                    if (pendingMigrations.Any())
                    {
                        dbLogger.LogInformation("Applying {Count} pending migrations", pendingMigrations.Count());
                        await context.Database.MigrateAsync();
                    }
                    else
                    {
                        dbLogger.LogInformation("Database is up to date");
                    }
                }
                else
                {
                    dbLogger.LogInformation("Creating database and applying migrations");
                    await context.Database.MigrateAsync();
                }
            }
            else
            {
                dbLogger.LogInformation("AutoMigrate disabled - validating database connection");
                var canConnect = await context.Database.CanConnectAsync();
                if (!canConnect)
                {
                    throw new InvalidOperationException(
                        "Cannot connect to database. Ensure the database exists and migrations have been applied manually using 'dotnet ef database update'.");
                }

                var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    dbLogger.LogWarning(
                        "Found {Count} pending migrations. Run 'dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi' to apply them.",
                        pendingMigrations.Count());
                }
                else
                {
                    dbLogger.LogInformation("Database connection validated - no pending migrations");
                }
            }

            // The demo account has a publicly known password, so only seed it where explicitly allowed.
            var seedDemoData = configuration.GetValue("DatabaseSettings:SeedDemoData", app.Environment.IsDevelopment());
            if (seedDemoData)
            {
                var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
                await SeedData.SeedDemoDataAsync(context, passwordService.CreatePasswordHash("DemoPassword123!"));
            }
        }
        catch (Exception ex)
        {
            dbLogger.LogError(ex, "An error occurred while initializing the database");
            throw;
        }
    }
}
