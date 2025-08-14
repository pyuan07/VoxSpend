using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using VoxSpend.Core.Mapping;
using VoxSpend.Data;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Helpers;

public abstract class TestBase
{
    protected TestDataBuilder DataBuilder { get; private set; } = null!;
    protected IMapper Mapper { get; private set; } = null!;

    [SetUp]
    public virtual void Setup()
    {
        DataBuilder = new TestDataBuilder();
        Mapper = CreateMapper();
    }

    [TearDown]
    public virtual void TearDown()
    {
        // Override in derived classes if needed
    }

    protected static IMapper CreateMapper()
    {
        var config = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile(typeof(TransactionMappingProfile));
            cfg.AddProfile(typeof(UserMappingProfile));
            cfg.AddProfile(typeof(CategoryMappingProfile));
            cfg.AddProfile(typeof(TagMappingProfile));
            cfg.AddProfile(typeof(BudgetMappingProfile));
        });

        return config.CreateMapper();
    }

    protected static AppDbContext CreateInMemoryDbContext(string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString())
            .Options;

        var mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
        var context = new AppDbContext(options, mockHttpContextAccessor.Object);
        return context;
    }

    protected static ServiceCollection CreateServiceCollection()
    {
        var services = new ServiceCollection();
        
        // Add AutoMapper
        services.AddAutoMapper(typeof(TransactionMappingProfile));
        
        // Add in-memory database
        services.AddDbContext<AppDbContext>(options =>
            options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        
        return services;
    }
}