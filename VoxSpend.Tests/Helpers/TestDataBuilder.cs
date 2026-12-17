using AutoFixture;
using VoxSpend.Core.DTOs;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;
using VoxSpend.WebApi.Models.Requests;

namespace VoxSpend.Tests.Helpers;

public class TestDataBuilder
{
    private readonly Fixture _fixture;

    public TestDataBuilder()
    {
        _fixture = new Fixture();
        ConfigureFixture();
    }

    private void ConfigureFixture()
    {
        // Configure circular reference behavior
        _fixture.Behaviors.OfType<ThrowingRecursionBehavior>().ToList()
            .ForEach(b => _fixture.Behaviors.Remove(b));
        _fixture.Behaviors.Add(new OmitOnRecursionBehavior());

        // Customize entity generation
        _fixture.Customize<User>(composer =>
            composer.With(u => u.Id, () => Guid.NewGuid())
                   .With(u => u.Email, () => $"test{Random.Shared.Next(1000, 9999)}@example.com")
                   .With(u => u.Username, () => $"user{Random.Shared.Next(1000, 9999)}")
                   .With(u => u.PasswordHash, "hashedpassword123")
                   .With(u => u.IsEmailVerified, true)
                   .With(u => u.CreatedAt, DateTimeOffset.UtcNow)
                   .Without(u => u.Transactions)
                   .Without(u => u.Budgets));

        _fixture.Customize<Category>(composer =>
            composer.With(c => c.Id, () => Random.Shared.Next(1, 1000))
                   .With(c => c.Name, () => $"Category {Random.Shared.Next(1, 100)}")
                   .With(c => c.Description, "Test Category Description")
                   .With(c => c.Icon, "wallet")
                   .With(c => c.Color, "#FF5722")
                   .With(c => c.Symbol, "$")
                   .With(c => c.Type, TransactionType.Expense)
                   .With(c => c.IsSystem, false)
                   .Without(c => c.User)
                   .Without(c => c.Transactions)
                   .Without(c => c.Budgets));

        _fixture.Customize<Tag>(composer =>
            composer.With(t => t.Id, () => Random.Shared.Next(1, 1000))
                   .With(t => t.Name, () => $"Tag{Random.Shared.Next(1, 100)}")
                   .With(t => t.Description, "Test Tag Description")
                   .With(t => t.Color, "#2196F3")
                   .With(t => t.UserId, () => Guid.NewGuid())
                   .With(t => t.CreatedAt, DateTimeOffset.UtcNow)
                   .With(t => t.UpdatedAt, DateTimeOffset.UtcNow)
                   .Without(t => t.User)
                   .Without(t => t.TransactionTags));

        _fixture.Customize<Transaction>(composer =>
            composer.With(t => t.Id, () => Random.Shared.NextInt64(1, 1000000))
                   .With(t => t.Amount, () => Random.Shared.Next(1, 1000))
                   .With(t => t.Description, () => $"Test Transaction {Random.Shared.Next(1, 100)}")
                   .With(t => t.UserId, () => Guid.NewGuid())
                   .With(t => t.AccountId, 1)
                   .With(t => t.Currency, Data.Enums.CurrencyCode.USD)
                   .With(t => t.Type, Data.Enums.TransactionType.Expense)
                   .With(t => t.TransactionDate, DateTimeOffset.UtcNow)
                   .Without(t => t.Category)
                   .Without(t => t.Account)
                   .Without(t => t.TransactionTags));
    }

    public User CreateUser(Action<User>? customize = null)
    {
        var user = _fixture.Create<User>();
        customize?.Invoke(user);
        return user;
    }

    public List<User> CreateUsers(int count = 3, Action<User, int>? customize = null)
    {
        return Enumerable.Range(0, count)
            .Select(i =>
            {
                var user = _fixture.Create<User>();
                customize?.Invoke(user, i);
                return user;
            }).ToList();
    }

    public Transaction CreateTransaction(Guid? userId = null, int? categoryId = null, Action<Transaction>? customize = null)
    {
        var transaction = _fixture.Create<Transaction>();
        
        if (userId.HasValue)
            transaction.UserId = userId.Value;
        
        if (categoryId.HasValue)
            transaction.CategoryId = categoryId.Value;
        
        customize?.Invoke(transaction);
        return transaction;
    }

    public List<Transaction> CreateTransactions(int count = 3, Guid? userId = null, Action<Transaction, int>? customize = null)
    {
        return Enumerable.Range(0, count)
            .Select(i =>
            {
                var transaction = _fixture.Create<Transaction>();
                if (userId.HasValue)
                    transaction.UserId = userId.Value;
                customize?.Invoke(transaction, i);
                return transaction;
            }).ToList();
    }

    public Category CreateCategory(Guid? userId = null, Action<Category>? customize = null)
    {
        var category = _fixture.Create<Category>();
        if (userId.HasValue)
            category.UserId = userId.Value;
        customize?.Invoke(category);
        return category;
    }

    public List<Category> CreateCategories(int count = 3, Guid? userId = null, Action<Category, int>? customize = null)
    {
        return Enumerable.Range(0, count)
            .Select(i =>
            {
                var category = _fixture.Create<Category>();
                if (userId.HasValue)
                    category.UserId = userId.Value;
                customize?.Invoke(category, i);
                return category;
            }).ToList();
    }

    public Tag CreateTag(Guid? userId = null, Action<Tag>? customize = null)
    {
        var tag = _fixture.Create<Tag>();
        if (userId.HasValue)
            tag.UserId = userId.Value;
        customize?.Invoke(tag);
        return tag;
    }

    public LoginRequest CreateLoginRequest(Action<LoginRequest>? customize = null)
    {
        var request = _fixture.Create<LoginRequest>();
        customize?.Invoke(request);
        return request;
    }

    public TransactionDto CreateTransactionDto(Action<TransactionDto>? customize = null)
    {
        var dto = _fixture.Create<TransactionDto>();
        customize?.Invoke(dto);
        return dto;
    }

    public UserDto CreateUserDto(Action<UserDto>? customize = null)
    {
        var dto = _fixture.Create<UserDto>();
        customize?.Invoke(dto);
        return dto;
    }

    public CategoryDto CreateCategoryDto(Action<CategoryDto>? customize = null)
    {
        var dto = _fixture.Create<CategoryDto>();
        customize?.Invoke(dto);
        return dto;
    }

    public T Create<T>(Action<T>? customize = null)
    {
        var item = _fixture.Create<T>();
        customize?.Invoke(item);
        return item;
    }

    public List<T> CreateMany<T>(int count = 3, Action<T, int>? customize = null)
    {
        return Enumerable.Range(0, count)
            .Select(i =>
            {
                var item = _fixture.Create<T>();
                customize?.Invoke(item, i);
                return item;
            }).ToList();
    }
}