using FFMpegCore;
using Microsoft.EntityFrameworkCore;
using NLog;
using NLog.Web;
using VoxSpend.Core.Interfaces;
using VoxSpend.Data;
using VoxSpend.Data.Converters;
using VoxSpend.WebApi.Extensions;
using VoxSpend.WebApi.Middleware;

var logger = NLog.LogManager.Setup()
                            .LoadConfigurationFromAppSettings()
                            .LoadConfigurationFromFile("nlog.config")
                            .GetCurrentClassLogger();

logger.Info("Application starting up");

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);

    builder.Host.UseNLog();

    builder.Configuration.ExpandEnvironmentPlaceholders();
    builder.AddVoxSpendMonitoring();
    builder.Configuration.ValidateVoxSpendConfiguration(builder.Environment);

    // Trust only the single reverse-proxy hop immediately in front of Kestrel (e.g. Azure App Service)
    builder.Services.AddVoxSpendForwardedHeaders();

    // Voice uploads are the only large request bodies; cap them globally (per-endpoint limits are in VoiceController).
    builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
        options.MultipartBodyLengthLimit = VoxSpend.WebApi.Controllers.VoiceController.MaxAudioUploadBytes);

    // Configure FFMpegCore binary location from appsettings if provided.
    // If empty or absent, FFMpegCore defaults to searching the system PATH.
    var ffmpegBinaryFolder = builder.Configuration["FFMpeg:BinaryFolder"];
    if (!string.IsNullOrWhiteSpace(ffmpegBinaryFolder))
    {
        GlobalFFOptions.Configure(opts => opts.BinaryFolder = ffmpegBinaryFolder);
        logger.Info($"FFMpegCore configured with explicit binary folder: {ffmpegBinaryFolder}");
    }
    else
    {
        logger.Info("FFMpegCore will use system PATH to locate ffmpeg");
    }

    builder.Services.AddControllers().AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler =
            System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new CurrencyCodeJsonConverter());
    });

    builder.Services.AddHttpContextAccessor();
    builder.Services.AddHttpClient();

    builder.Services
        .AddVoxSpendDatabase(builder.Configuration)
        .AddVoxSpendCaching()
        .AddVoxSpendAuthentication(builder.Configuration)
        .AddVoxSpendRateLimiting(builder.Configuration)
        .AddVoxSpendRepositories(builder.Configuration)
        .AddVoxSpendApplicationServices(builder.Configuration)
        .AddVoxSpendVoiceServices(builder.Configuration)
        .AddVoxSpendAudioPipeline(builder.Configuration)
        .AddVoxSpendCors(builder.Configuration, builder.Environment);

    if (builder.Environment.IsDevelopment())
    {
        builder.Services.AddVoxSpendSwagger();
    }

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database");

    var app = builder.Build();

    await app.InitializeDatabaseAsync();

    app.UseForwardedHeaders();

    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    app.UseVoxSpendSecurityHeaders();

    app.UseDefaultFiles();
    app.UseStaticFiles();

    if (app.Environment.IsDevelopment())
    {
        app.UseVoxSpendSwagger();
    }

    // Auto-append Bearer prefix when a bare token is passed without a scheme
    app.UseBearerPrefixForBareTokens();

    app.UseCors("AllowVoxSpendClient");
    app.UseMiddleware<ExceptionHandlingMiddleware>();
    app.UseAuthentication();
    app.UseVoxSpendMonitoring(app.Configuration);
    // After authentication so policies can partition signed-in callers by user id, not just IP
    app.UseRateLimiter();
    app.UseAuthorization();
    app.MapHealthChecks("/healthcheck");
    app.MapControllers();
    app.MapFallbackToFile("/index.html");

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Application stopped due to exception");
    throw;
}
finally
{
    NLog.LogManager.Shutdown();
}

public partial class Program { }
