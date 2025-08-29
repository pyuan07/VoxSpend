using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using VoxSpend.WebApi.Extensions;
using VoxSpend.WebApi.Middleware;
using VoxSpend.Core.Mapping;
using VoxSpend.WebApi.Mapping;
using System.Reflection;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Data;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Data.Converters;
using NLog;
using NLog.Web;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.Voices;
using VoxSpend.Core.Services.OAuth;
using System.Security.Claims;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Interfaces.Voices;
using VoxSpend.Data.Entities;

// Initialize NLog
var logger = NLog.LogManager.Setup()
                            .LoadConfigurationFromAppSettings()
                            .LoadConfigurationFromFile("nlog.config")
                            .GetCurrentClassLogger();

logger.Info("Application starting up");

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Configure NLog for Dependency Injection
    builder.Host.UseNLog();

    // Add services to the container.
    builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new CurrencyCodeJsonConverter());
    });

    // Configure DbContext with PostgreSQL
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"), npgsqlOptions =>
        {
            npgsqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorCodesToAdd: null);
            npgsqlOptions.CommandTimeout(120); // Set command timeout to 2 minutes
        }));


    // Add HttpContextAccessor
    builder.Services.AddHttpContextAccessor();

    // Add memory caching with proper limits to prevent memory leaks
    builder.Services.AddMemoryCache(options =>
    {
        options.SizeLimit = 1024; // Limit cache size to prevent unbounded growth
        options.TrackStatistics = true; // Enable statistics for monitoring
        options.CompactionPercentage = 0.25; // Remove 25% of entries when limit is reached
    });
    
    // Register cache service with proper lifecycle management
    builder.Services.AddSingleton<ICacheService, MemoryCacheService>();

    // Register rate limiting monitoring service
    builder.Services.AddSingleton<VoxSpend.WebApi.Services.IRateLimitMonitoringService, VoxSpend.WebApi.Services.RateLimitMonitoringService>();

    // Register AutoMapper - explicitly specify assemblies to avoid ambiguity
    builder.Services.AddAutoMapper(config => {
        config.AddMaps(Assembly.GetAssembly(typeof(TransactionMappingProfile)));
        config.AddMaps(Assembly.GetAssembly(typeof(UserMappingProfile)));
        config.AddMaps(Assembly.GetAssembly(typeof(CategoryMappingProfile))); 
        config.AddMaps(Assembly.GetAssembly(typeof(BudgetMappingProfile)));
        config.AddMaps(Assembly.GetAssembly(typeof(TagMappingProfile)));
        config.AddMaps(Assembly.GetAssembly(typeof(AccountMappingProfile)));
        
        // Conditionally add RecurringTransaction mapping profile
        if (builder.Configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
        {
            config.AddMaps(Assembly.GetAssembly(typeof(RecurringTransactionMappingProfile)));
        }
    });

    // Configure Authentication
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;

    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["JwtSettings:Secret"]))
        };
    });

    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("UserPolicy", policy => policy.RequireClaim(ClaimTypes.NameIdentifier)); // Maps to "sub" or "nameid"
    });

    // Add comprehensive rate limiting with configuration-based policies
    builder.Services.AddVoxSpendRateLimiting(builder.Configuration);

    // Register repositories
    builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
    builder.Services.AddScoped<ITransactionRepository, TransactionRepository>();
    builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
    builder.Services.AddScoped<IUserRepository, UserRepository>();
    builder.Services.AddScoped<IBudgetRepository, BudgetRepository>();
    builder.Services.AddScoped<IAccountRepository, AccountRepository>();
    builder.Services.AddScoped<IRepository<ExchangeRate>, Repository<ExchangeRate>>();
    // Conditionally register RecurringTransaction repositories
    if (builder.Configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
    {
        builder.Services.AddScoped<IRecurringTransactionRepository, RecurringTransactionRepository>();
        builder.Services.AddScoped<IRecurringTransactionExecutionRepository, RecurringTransactionExecutionRepository>();
    }


    // Register refactored authentication services
    builder.Services.AddScoped<ITokenService, TokenService>();
    builder.Services.AddScoped<IPasswordService, PasswordService>();
    
    // Register OAuth services
    builder.Services.AddScoped<GoogleOAuthService>();
    builder.Services.AddScoped<MicrosoftOAuthService>();
    builder.Services.AddScoped<IOAuthServiceFactory, OAuthServiceFactory>();
    
    // Register clean auth service
    builder.Services.AddScoped<IAuthService, AuthService>();

    // Register other services
    builder.Services.AddScoped<ITransactionService, TransactionService>();
    builder.Services.AddScoped<ICategoryService, CategoryService>();
    builder.Services.AddScoped<ITagService, TagService>();
    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<ITransactionProcessingService, TransactionProcessingService>();
    builder.Services.AddScoped<IBudgetService, BudgetService>();
    builder.Services.AddScoped<IAccountService, AccountService>();
    builder.Services.AddScoped<ICurrencyRateService, CurrencyRateService>();
    builder.Services.AddScoped<ITransferService, TransferService>();
    // Conditionally register RecurringTransaction service and background service
    if (builder.Configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
    {
        builder.Services.AddScoped<IRecurringTransactionService, RecurringTransactionService>();
        builder.Services.AddHostedService<RecurringTransactionBackgroundService>();
    }
    
    // Register background services
    builder.Services.AddHostedService<ExchangeRateBackgroundService>();

    builder.Services.AddScoped<IAiService, OpenRouterService>();
    
    // Configure HttpClient for voice services
    builder.Services.AddHttpClient("VoskDownload", client => {
        client.Timeout = TimeSpan.FromMinutes(30); // Large language models can take significant time to download
        client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
    });
    
    // Add a named HttpClient for Deepgram with timeout configuration
    builder.Services.AddHttpClient("Deepgram", client => {
        client.Timeout = TimeSpan.FromMinutes(1); // Typical API timeout
        client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
    });

    // Add HttpClient for currency rate service
    builder.Services.AddHttpClient<CurrencyRateService>(client => {
        client.Timeout = TimeSpan.FromSeconds(30);
        client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
    });

    // Register voice services
    builder.Services.AddScoped<IVoiceServiceProvider, VoiceServiceProvider>();
    builder.Services.AddScoped<VoskVoiceService>();
    builder.Services.AddScoped<DeepgramVoiceService>();

    // Get the default provider from configuration
    string defaultProvider = builder.Configuration["VoiceSettings:DefaultProvider"] ?? "vosk";

    // Register the IVoiceService based on the default provider in configuration
    if (string.Equals(defaultProvider, "deepgram", StringComparison.OrdinalIgnoreCase))
    {
        // Use Deepgram as the default
        builder.Services.AddScoped<IVoiceService>(sp => sp.GetRequiredService<DeepgramVoiceService>());
        logger.Info("Deepgram registered as the default voice service");
    }
    else
    {
        // Use Vosk as the default
        builder.Services.AddScoped<IVoiceService>(sp => sp.GetRequiredService<VoskVoiceService>());
        logger.Info("Vosk registered as the default voice service");
    }

    // General HttpClient factory
    builder.Services.AddHttpClient();

    // Configure CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AllowVoxSpendClient", policy =>
        {
            // For development: Allow localhost with credentials
            if (builder.Environment.IsDevelopment())
            {
                policy.WithOrigins(
                          "http://localhost:5173",
                          "https://localhost:5173")
                      .AllowAnyMethod()
                      .AllowAnyHeader()
                      .AllowCredentials();
            }
            else
            {
                // For production: Allow multiple frontend origins
                var configuredUrls = new[]
                {
                    builder.Configuration["FRONTEND_URL"] ?? "https://voxspend.vercel.app",
                    "https://voxspend-demo.vercel.app" // Additional Vercel domains
                };
                
                // Allow any vercel.app subdomain by checking origin dynamically
                policy.SetIsOriginAllowed(origin =>
                {
                    // Allow configured URLs
                    if (configuredUrls.Contains(origin, StringComparer.OrdinalIgnoreCase))
                        return true;
                    
                    // Allow any vercel.app subdomain
                    if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                    {
                        return uri.Host.EndsWith(".vercel.app", StringComparison.OrdinalIgnoreCase) ||
                               uri.Host.Equals("vercel.app", StringComparison.OrdinalIgnoreCase);
                    }
                    
                    return false;
                })
                .AllowAnyMethod()
                .AllowAnyHeader()
                .AllowCredentials();
            }
        });
    });

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new OpenApiInfo { 
            Title = "VoxSpend API", 
            Version = "v1",
            Description = "API for voice-based Transaction tracking application"
        });
        
        // Configure Swagger to use JWT Authentication
        c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: {token}\"",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer"
        });

        c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new string[] {}
                }
            });
    });

    var app = builder.Build();

    // Initialize database with hybrid migration approach
    using (var scope = app.Services.CreateScope())
    {
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var dbLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        
        try
        {
            var autoMigrate = configuration.GetValue<bool>("DatabaseSettings:AutoMigrate", false);
            
            if (autoMigrate)
            {
                dbLogger.LogInformation("AutoMigrate enabled - checking for pending migrations");
                
                // Check if database exists and has migration history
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
                
                // Just validate that we can connect to the database
                var canConnect = await context.Database.CanConnectAsync();
                if (!canConnect)
                {
                    throw new InvalidOperationException("Cannot connect to database. Ensure the database exists and migrations have been applied manually using 'dotnet ef database update'.");
                }
                
                // Check for pending migrations and warn if any exist
                var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
                if (pendingMigrations.Any())
                {
                    dbLogger.LogWarning("Found {Count} pending migrations. Run 'dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi' to apply them.", pendingMigrations.Count());
                }
                else
                {
                    dbLogger.LogInformation("Database connection validated - no pending migrations");
                }
            }
            
            // Seed demo data
            await SeedData.SeedDemoDataAsync(context);
        }
        catch (Exception ex)
        {
            dbLogger.LogError(ex, "An error occurred while initializing the database");
            throw;
        }
    }

    app.UseDefaultFiles();
    app.UseStaticFiles();

    // Configure the HTTP request pipeline.
    // Enable Swagger in all environments for API documentation
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "VoxSpend API v1");
        c.RoutePrefix = "swagger"; // Make Swagger available at /swagger
    });

    // auto append Bearer to Authorization header if not present
    app.Use(async (context, next) =>
    {
        var token = context.Request.Headers["Authorization"].FirstOrDefault()?.Split(" ").Last();
        if (token != null && !context.Request.Headers["Authorization"].ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            context.Request.Headers["Authorization"] = $"Bearer {token}";
        }
        await next();
    });

    app.MapGet("/healthcheck", () => "Healthy");

    app.UseHttpsRedirection();

    // Use custom middleware
    app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

    // Use CORS
    app.UseCors("AllowVoxSpendClient");

    // Add rate limiting middleware before authentication
    app.UseRateLimiter();

    // Add authentication middleware before authorization
    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();

    app.MapFallbackToFile("/index.html");

    app.Run();
}
catch (Exception ex)
{
    // Catch setup errors
    logger.Error(ex, "Application stopped due to exception");
    throw;
}
finally
{
    // Ensure to flush and stop internal timers/threads before application exit
    NLog.LogManager.Shutdown();
}

// Make the implicit Program class public for testing purposes
public partial class Program { }
