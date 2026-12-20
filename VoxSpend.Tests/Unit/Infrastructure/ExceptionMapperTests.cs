using System.Net;
using FluentAssertions;
using VoxSpend.Core.Exceptions;
using VoxSpend.WebApi.Infrastructure;

namespace VoxSpend.Tests.Unit.Infrastructure;

[TestFixture]
public class ExceptionMapperTests
{
    [Test]
    public void Map_ValidationException_Returns400WithCodeAndErrors()
    {
        var error = ExceptionMapper.Map(new ValidationException("Invalid input", new[] { "Amount is required" }));

        error.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        error.ErrorCode.Should().Be("VALIDATION_FAILED");
        error.ValidationErrors.Should().ContainSingle().Which.Should().Be("Amount is required");
    }

    [Test]
    public void Map_EntityNotFoundException_Returns404()
    {
        var error = ExceptionMapper.Map(new EntityNotFoundException(typeof(VoxSpend.Data.Entities.Transaction), 42));

        error.StatusCode.Should().Be(HttpStatusCode.NotFound);
        error.ErrorCode.Should().NotBeNullOrEmpty();
    }

    [Test]
    public void Map_ConcurrentRefreshException_Returns409SoTheCookieIsKept()
    {
        var error = ExceptionMapper.Map(new ConcurrentRefreshException("Token was refreshed by another request"));

        error.StatusCode.Should().Be(HttpStatusCode.Conflict);
        error.ErrorCode.Should().Be("CONCURRENT_REFRESH");
    }

    [Test]
    public void EntityNotFoundException_KeepsTheEntityTypeAndId()
    {
        var withEntity = new EntityNotFoundException(typeof(VoxSpend.Data.Entities.Transaction), 42);
        var withMessage = new EntityNotFoundException("Budget not found");

        withEntity.EntityType.Should().Be(typeof(VoxSpend.Data.Entities.Transaction));
        withEntity.EntityId.Should().Be(42);
        withMessage.EntityType.Should().BeNull();
        withMessage.EntityId.Should().BeNull();
    }

    [Test]
    public void Map_UnauthorizedAccessException_Returns401WithMessage()
    {
        var error = ExceptionMapper.Map(new UnauthorizedAccessException("Account does not belong to user"));

        error.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        error.Message.Should().Be("Account does not belong to user");
    }

    [Test]
    public void Map_AiDailyLimitExceededException_Returns429WithCode()
    {
        var error = ExceptionMapper.Map(new AiDailyLimitExceededException("You've used today's 5 free AI requests."));

        error.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        error.Message.Should().Be("You've used today's 5 free AI requests.");
        error.ErrorCode.Should().Be(AiDailyLimitExceededException.Code);
    }

    [Test]
    public void Map_ArgumentException_Returns400WithMessage()
    {
        var error = ExceptionMapper.Map(new ArgumentException("Insufficient balance"));

        error.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        error.Message.Should().Be("Insufficient balance");
    }

    [Test]
    public void Map_UnexpectedException_Returns500WithoutLeakingDetails()
    {
        var error = ExceptionMapper.Map(new Exception("Npgsql: password authentication failed for user postgres"), "Error retrieving transactions");

        error.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        error.Message.Should().Be("Error retrieving transactions");
        error.Message.Should().NotContain("postgres");
        error.ErrorCode.Should().Be(ExceptionMapper.InternalErrorCode);
    }
}
