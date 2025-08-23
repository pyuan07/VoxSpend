using AutoMapper;
using FluentAssertions;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Filters;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class TransactionServiceTests : TestBase
{
    private Mock<ITransactionRepository> _transactionRepositoryMock = null!;
    private Mock<ICategoryService> _categoryServiceMock = null!;
    private Mock<ITagService> _tagServiceMock = null!;
    private TransactionService _transactionService = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _transactionRepositoryMock = TestMockFactory.CreateTransactionRepositoryMock();
        _categoryServiceMock = TestMockFactory.CreateCategoryServiceMock();
        _tagServiceMock = TestMockFactory.CreateTagServiceMock();

        // Create additional required mocks
        var accountServiceMock = new Mock<IAccountService>();
        var currencyRateServiceMock = new Mock<ICurrencyRateService>();
        var userServiceMock = new Mock<IUserService>();
        var mapperMock = new Mock<IMapper>();

        _transactionService = new TransactionService(
            _transactionRepositoryMock.Object,
            _categoryServiceMock.Object,
            _tagServiceMock.Object,
            accountServiceMock.Object,
            mapperMock.Object,
            currencyRateServiceMock.Object,
            userServiceMock.Object);
    }

    [Test]
    public async Task GetTransactionByIdAsync_WithValidId_ReturnsTransaction()
    {
        // Arrange
        var transactionId = 1;
        var userId = Guid.NewGuid();
        var transaction = DataBuilder.CreateTransaction(userId, null, t => 
        {
            t.Id = transactionId;
        });

        _transactionRepositoryMock.Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<Transaction, bool>>>()))
            .ReturnsAsync(transaction);

        // Act
        var result = await _transactionService.GetTransactionByIdAsync(transactionId, userId);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(transactionId);
        result.UserId.Should().Be(userId);
    }

    [Test]
    public async Task CreateTransactionAsync_WithValidData_ReturnsCreatedTransaction()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var categoryId = 1;
        var createDto = new CreateTransactionDto
        {
            Description = "Test Transaction",
            Amount = 100m,
            Type = Data.Enums.TransactionType.Expense,
            CategoryId = categoryId
        };

        var categoryDto = DataBuilder.CreateCategoryDto(c => c.Id = categoryId);
        var createdTransaction = DataBuilder.CreateTransaction(userId, categoryId, t => 
        {
            t.Description = createDto.Description;
            t.Amount = createDto.Amount;
        });

        _categoryServiceMock.Setup(x => x.GetCategoryByIdAsync(categoryId))
            .ReturnsAsync(categoryDto);

        _transactionRepositoryMock.Setup(x => x.AddAsync(It.IsAny<Transaction>()))
            .ReturnsAsync(createdTransaction);

        // Act
        var result = await _transactionService.CreateTransactionAsync(createDto, userId);

        // Assert
        result.Should().NotBeNull();
        result.Description.Should().Be(createDto.Description);
        result.Amount.Should().Be(createDto.Amount);
        result.UserId.Should().Be(userId);
    }

    [Test]
    public async Task DeleteTransactionAsync_WithValidId_ReturnsTrue()
    {
        // Arrange
        var transactionId = 1L;
        var userId = Guid.NewGuid();
        var transaction = DataBuilder.CreateTransaction(userId, null, t => 
        {
            t.Id = transactionId;
        });

        _transactionRepositoryMock.Setup(x => x.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<System.Func<Transaction, bool>>>()))
            .ReturnsAsync(transaction);

        _transactionRepositoryMock.Setup(x => x.DeleteAsync(It.IsAny<Transaction>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _transactionService.DeleteTransactionAsync(transactionId, userId);

        // Assert
        result.Should().BeTrue();
        _transactionRepositoryMock.Verify(x => x.DeleteAsync(It.IsAny<Transaction>()), Times.Once);
    }

    [Test]
    public async Task SearchTransactionsAsync_WithValidTerm_ReturnsTransactions()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var searchTerm = "test";
        var transactions = new List<Transaction>
        {
            DataBuilder.CreateTransaction(userId, null, t => { t.Description = "Test transaction"; }),
            DataBuilder.CreateTransaction(userId, null, t => { t.Description = "Another test"; })
        };

        _transactionRepositoryMock.Setup(x => x.SearchTransactionsAsync(userId, searchTerm))
            .ReturnsAsync(transactions);

        // Act
        var result = await _transactionService.SearchTransactionsAsync(userId, searchTerm);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);
    }
}