using System.Linq.Expressions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Interfaces.Repositories;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a user links Google or Microsoft to their VoxSpend account. One provider identity may belong to
/// only one user, and a user's existing link is never silently swapped for another identity.
/// </summary>
[TestFixture]
public class UserServiceExternalLoginTests : TestBase
{
    private AppDbContext _db = null!;
    private UserService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _service = new UserService(
            new Repository<User>(_db),
            new Repository<Account>(_db),
            new Repository<UserExternalLogin>(_db));
    }

    [TearDown]
    public override void TearDown()
    {
        _db.Dispose();
        base.TearDown();
    }

    private async Task<User> AddUserAsync(string email)
    {
        var user = new User { Id = Guid.NewGuid(), Email = email, Username = email, PasswordHash = "PBKDF2:1:a:b" };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    [Test]
    public async Task Link_ToADemoAccount_IsRefused()
    {
        var user = await AddUserAsync("demo-1" + VoxSpend.Core.Services.Demo.DemoAccounts.EmailSuffix);

        await FluentActions.Awaiting(() => _service.LinkExternalLoginAsync(user.Id, "Google", "g-1"))
            .Should().ThrowAsync<InvalidOperationException>().WithMessage("*demo*");
    }

    [Test]
    public async Task Link_NewIdentity_IsFoundByProviderId()
    {
        var user = await AddUserAsync("me@example.com");

        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");

        var found = await _service.GetUserByExternalIdAsync("g-1", "Google");
        found!.Id.Should().Be(user.Id);
        found.ExternalLogins.Should().ContainSingle(l => l.Provider == "Google");
    }

    [Test]
    public async Task Link_SameIdentityTwice_IsANoOp()
    {
        var user = await AddUserAsync("me@example.com");
        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");

        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");

        _db.UserExternalLogins.Should().ContainSingle();
    }

    [Test]
    public async Task Link_IdentityOwnedByAnotherUser_IsRefused()
    {
        var owner = await AddUserAsync("owner@example.com");
        var other = await AddUserAsync("other@example.com");
        await _service.LinkExternalLoginAsync(owner.Id, "Google", "g-1");

        var act = () => _service.LinkExternalLoginAsync(other.Id, "Google", "g-1");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*another user*");
    }

    [Test]
    public async Task Link_SecondAccountOfSameProvider_IsRefusedAndKeepsTheFirst()
    {
        var user = await AddUserAsync("me@example.com");
        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");

        var act = () => _service.LinkExternalLoginAsync(user.Id, "Google", "g-2");

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already linked*");
        (await _service.GetUserByExternalIdAsync("g-1", "Google")).Should().NotBeNull();
        (await _service.GetUserByExternalIdAsync("g-2", "Google")).Should().BeNull();
    }

    [Test]
    public async Task Link_DifferentProviders_AreBothKept()
    {
        var user = await AddUserAsync("me@example.com");

        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");
        await _service.LinkExternalLoginAsync(user.Id, "Microsoft", "ms-1");

        var found = await _service.GetUserByIdAsync(user.Id);
        found!.ExternalLogins.Select(l => l.Provider).Should().BeEquivalentTo("Google", "Microsoft");
    }

    [Test]
    public async Task UnlinkAll_RemovesOnlyThatUsersLinks()
    {
        var user = await AddUserAsync("me@example.com");
        var other = await AddUserAsync("other@example.com");
        await _service.LinkExternalLoginAsync(user.Id, "Google", "g-1");
        await _service.LinkExternalLoginAsync(user.Id, "Microsoft", "ms-1");
        await _service.LinkExternalLoginAsync(other.Id, "Google", "g-2");

        await _service.UnlinkAllExternalLoginsAsync(user.Id);

        _db.UserExternalLogins.Should().ContainSingle(l => l.UserId == other.Id);
    }

    private UserService CreateServiceWithExternalLoginAddException(Exception exception)
    {
        var externalLogins = new Mock<IRepository<UserExternalLogin>>();
        externalLogins
            .Setup(r => r.FirstOrDefaultAsync(It.IsAny<Expression<Func<UserExternalLogin, bool>>>()))
            .ReturnsAsync((UserExternalLogin?)null);
        externalLogins
            .Setup(r => r.AddAsync(It.IsAny<UserExternalLogin>()))
            .ThrowsAsync(exception);

        return new UserService(
            new Repository<User>(_db),
            new Repository<Account>(_db),
            externalLogins.Object);
    }

    [Test]
    public async Task Link_UniqueViolationOnSave_ThrowsAlreadyLinkedWithInnerException()
    {
        var dbEx = new DbUpdateException("duplicate", new PostgresException("duplicate", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation));
        var service = CreateServiceWithExternalLoginAddException(dbEx);

        var act = () => service.LinkExternalLoginAsync(Guid.NewGuid(), "Google", "g-race");

        var thrown = await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*already linked*");
        thrown.Which.InnerException.Should().BeSameAs(dbEx);
    }

    [Test]
    public async Task Link_NonUniqueDbUpdateException_RethrowsOriginalException()
    {
        var dbEx = new DbUpdateException("fk error", new PostgresException("fk", "ERROR", "ERROR", PostgresErrorCodes.ForeignKeyViolation));
        var service = CreateServiceWithExternalLoginAddException(dbEx);

        var act = () => service.LinkExternalLoginAsync(Guid.NewGuid(), "Google", "g-fk");

        await act.Should().ThrowAsync<DbUpdateException>().Where(ex => ReferenceEquals(ex, dbEx));
    }
}
