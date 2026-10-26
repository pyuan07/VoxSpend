using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Interfaces.AI;
using VoxSpend.Core.Services;
using VoxSpend.Core.Services.Ai;
using VoxSpend.Core.Services.OAuth;

namespace VoxSpend.WebApi.Extensions;

public static class ApplicationServicesExtensions
{
    public static IServiceCollection AddVoxSpendApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Auth services
        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IUriValidationService, UriValidationService>();
        services.AddScoped<IEmailSender, LoggingEmailSender>(); // replace with a real provider
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddScoped<IAuthService, AuthService>();

        // OAuth
        services.AddScoped<GoogleOAuthService>();
        services.AddScoped<MicrosoftOAuthService>();
        services.AddScoped<IOAuthServiceFactory, OAuthServiceFactory>();

        // Domain services
        services.AddScoped<IAccountBalanceService, AccountBalanceService>();
        services.AddScoped<ITransactionAnalyticsService, TransactionAnalyticsService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ITransactionProcessingService, TransactionProcessingService>();
        services.AddScoped<IBudgetService, BudgetService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ICurrencyRateService, CurrencyRateService>();
        services.AddScoped<ITransferService, TransferService>();

        // AI
        services.AddScoped<IAiService, OpenRouterService>();

        // Currency rate HttpClient
        services.AddHttpClient<CurrencyRateService>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.Add("User-Agent", "VoxSpend/1.0");
        });

        // Background services
        services.AddHostedService<ExchangeRateBackgroundService>();

        if (configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
        {
            services.AddScoped<IRecurringTransactionService, RecurringTransactionService>();
            services.AddHostedService<RecurringTransactionBackgroundService>();
        }

        return services;
    }
}
