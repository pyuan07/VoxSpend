using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Data.Repositories.Implementations;

namespace VoxSpend.WebApi.Extensions;

public static class RepositoryExtensions
{
    public static IServiceCollection AddVoxSpendRepositories(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IBudgetRepository, BudgetRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserAiCredentialRepository, UserAiCredentialRepository>();
        services.AddScoped<IAiDailyUsageRepository, AiDailyUsageRepository>();
        services.AddScoped<IRepository<ExchangeRate>, Repository<ExchangeRate>>();
        services.AddScoped<IExchangeRateRepository, ExchangeRateRepository>();

        if (configuration.GetValue<bool>("FeatureFlags:EnableRecurringTransactions", false))
        {
            services.AddScoped<IRecurringTransactionRepository, RecurringTransactionRepository>();
            services.AddScoped<IRecurringTransactionExecutionRepository, RecurringTransactionExecutionRepository>();
        }

        return services;
    }
}
