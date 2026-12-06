using FluentAssertions;
using VoxSpend.Core.Services;
using VoxSpend.Data;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Repositories.Implementations;
using VoxSpend.Tests.Helpers;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: a new OAuth user needs a username nobody has yet (OAuthAccountResolver asks before creating one).
/// </summary>
[TestFixture]
public class UserServiceUsernameTests : TestBase
{
    private AppDbContext _db = null!;
    private UserService _service = null!;

    [SetUp]
    public override void Setup()
    {
        base.Setup();
        _db = CreateInMemoryDbContext();
        _db.Users.Add(DataBuilder.CreateUser(u => u.Username = "John Smith"));
        _db.SaveChanges();
        _service = new UserService(
            new Repository<User>(_db),
            new Repository<Account>(_db),
            new Repository<UserExternalLogin>(_db));
    }

    [TearDown]
    public override void TearDown() => _db.Dispose();

    [TestCase("John Smith", true)]
    [TestCase("john smith", true)] // the same case-insensitive check CreateUserAsync makes
    [TestCase("John Smith-1a2b", false)]
    public async Task IsUsernameTaken_MatchesExistingUsernamesIgnoringCase(string username, bool expected)
    {
        (await _service.IsUsernameTakenAsync(username)).Should().Be(expected);
    }
}
