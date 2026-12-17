using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using VoxSpend.Core.DTOs;
using VoxSpend.Core.Interfaces;
using VoxSpend.WebApi.Controllers;
using VoxSpend.WebApi.Models.Common;

namespace VoxSpend.Tests.Unit.Controllers;

[TestFixture]
public class BudgetsControllerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private Mock<IBudgetService> _budgetService = null!;
    private BudgetsController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _budgetService = new Mock<IBudgetService>();
        _controller = new BudgetsController(_budgetService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(
                        new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, _userId.ToString()) }, "Test"))
                }
            }
        };
    }

    [Test]
    public async Task GetBudgets_ReturnsUserBudgets()
    {
        var expected = new[] { new BudgetDto { Id = 1, CategoryId = 101, Amount = 300m } };
        _budgetService.Setup(s => s.GetBudgetsAsync(_userId)).ReturnsAsync(expected);

        var result = await _controller.GetBudgets();

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<IReadOnlyList<BudgetDto>>>().Subject;
        payload.Success.Should().BeTrue();
        payload.Data.Should().BeSameAs(expected);
    }

    [Test]
    public async Task GetStatus_PassesExplicitPeriodAndTimeZone()
    {
        var expected = new BudgetStatusDto { Year = 2026, Month = 4, Currency = "USD" };
        _budgetService.Setup(s => s.GetStatusAsync(_userId, 2026, 4, "Asia/Kuala_Lumpur")).ReturnsAsync(expected);

        var result = await _controller.GetStatus(2026, 4, "Asia/Kuala_Lumpur");

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<BudgetStatusDto>>().Subject;
        payload.Data.Should().BeSameAs(expected);
    }

    [Test]
    public async Task GetBudget_WhenNotFound_ReturnsNotFound()
    {
        _budgetService.Setup(s => s.GetBudgetByIdAsync(99, _userId)).ReturnsAsync((BudgetDto?)null);

        var result = await _controller.GetBudget(99);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Test]
    public async Task GetBudget_WhenFound_ReturnsOk()
    {
        var expected = new BudgetDto { Id = 5, CategoryId = 101, Amount = 200m };
        _budgetService.Setup(s => s.GetBudgetByIdAsync(5, _userId)).ReturnsAsync(expected);

        var result = await _controller.GetBudget(5);

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var payload = ok.Value.Should().BeOfType<ApiResponse<BudgetDto>>().Subject;
        payload.Data.Should().BeSameAs(expected);
    }

    [Test]
    public async Task CreateUpdateAndDelete_DelegateToBudgetService()
    {
        var dto = new SaveBudgetDto { CategoryId = 101, Amount = 500m, Notes = "Groceries" };
        var created = new BudgetDto { Id = 7, CategoryId = 101, Amount = 500m };
        var updated = new BudgetDto { Id = 7, CategoryId = 101, Amount = 600m };

        _budgetService.Setup(s => s.CreateBudgetAsync(dto, _userId)).ReturnsAsync(created);
        _budgetService.Setup(s => s.UpdateBudgetAsync(7, dto, _userId)).ReturnsAsync(updated);

        var createResult = await _controller.CreateBudget(dto);
        createResult.Should().BeOfType<OkObjectResult>();

        var updateResult = await _controller.UpdateBudget(7, dto);
        updateResult.Should().BeOfType<OkObjectResult>();

        var deleteResult = await _controller.DeleteBudget(7);
        deleteResult.Should().BeOfType<OkObjectResult>();
        _budgetService.Verify(s => s.DeleteBudgetAsync(7, _userId), Times.Once);
    }
}
