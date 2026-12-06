using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Npgsql;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Models.OAuth;
using VoxSpend.Core.Services.OAuth;
using VoxSpend.Data.Entities;
using VoxSpend.Data.Enums;

namespace VoxSpend.Tests.Unit.Services;

/// <summary>
/// Scenario: someone signs in with Google or Microsoft. They must land in the account that belongs to
/// that provider identity, and never in someone else's account just because the provider reports the same email.
/// </summary>
[TestFixture]
public class OAuthAccountResolverTests
{
    private Mock<IUserService> _users = null!;
    private Mock<IRefreshTokenService> _sessions = null!;
    private OAuthAccountResolver _resolver = null!;
    private readonly List<User> _store = new();

    [SetUp]
    public void Setup()
    {
        _store.Clear();
        _users = new Mock<IUserService>();
        _users.Setup(u => u.GetUserByExternalIdAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((string id, string provider) => _store.FirstOrDefault(u => u.ExternalLogins.Any(l => l.ProviderUserId == id && l.Provider == provider))!);
        _users.Setup(u => u.GetUserByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync((string email) => _store.FirstOrDefault(u => u.Email == email)!);
        _users.Setup(u => u.UpdateUser(It.IsAny<User>())).ReturnsAsync(true);
        _users.Setup(u => u.IsUsernameTakenAsync(It.IsAny<string>()))
            .ReturnsAsync((string name) => _store.Any(u => string.Equals(u.Username, name, StringComparison.OrdinalIgnoreCase)));
        _users.Setup(u => u.LinkExternalLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .Callback((Guid userId, string provider, string providerUserId) =>
            {
                var user = _store.First(u => u.Id == userId);
                user.ExternalLogins.Add(new UserExternalLogin
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    Provider = provider,
                    ProviderUserId = providerUserId,
                    CreatedAt = DateTimeOffset.UtcNow
                });
            })
            .Returns(Task.CompletedTask);
        _users.Setup(u => u.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CurrencyCode?>()))
            .ReturnsAsync((string email, string name, string hash, CurrencyCode? _) =>
            {
                var user = new User { Id = Guid.NewGuid(), Email = email, Username = name, PasswordHash = hash };
                _store.Add(user);
                return user;
            });
        _users.Setup(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task<(User, bool)>>>()))
            .Returns(async (Func<Task<(User, bool)>> operation) =>
            {
                _inTransaction = true;
                try { return await operation(); }
                finally { _inTransaction = false; }
            });
        _sessions = new Mock<IRefreshTokenService>();
        _resolver = new OAuthAccountResolver(_users.Object, _sessions.Object);
    }

    private bool _inTransaction;

    private User AddUser(string email, string passwordHash = "PBKDF2:1:a:b", bool verified = false, string? externalId = null, string? provider = null)
    {
        var user = new User
        {
            Id = Guid.NewGuid(), Email = email, Username = email, PasswordHash = passwordHash,
            IsEmailVerified = verified
        };
        if (externalId != null && provider != null)
        {
            user.ExternalLogins.Add(new UserExternalLogin
            {
                Id = Guid.NewGuid(),
                UserId = user.Id,
                Provider = provider,
                ProviderUserId = externalId,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }
        _store.Add(user);
        return user;
    }

    private static OAuthUserInfo Info(string id, string email, bool verified) =>
        new() { Id = id, Email = email, EmailVerified = verified, Name = "Someone" };

    [Test]
    public async Task LinkedIdentity_SignsIntoThatAccount_EvenIfEmailNowDiffers()
    {
        var owner = AddUser("old@example.com", verified: true, externalId: "ms-123", provider: "Microsoft");

        var (user, isNew) = await _resolver.ResolveAsync(Info("ms-123", "new@example.com", false), "Microsoft", null);

        user.Should().BeSameAs(owner);
        isNew.Should().BeFalse();
    }

    [Test]
    public async Task UnverifiedProviderEmail_MatchingExistingAccount_IsRefused()
    {
        // The nOAuth attack: a work-account admin sets mail = victim's address
        var victim = AddUser("victim@gmail.com", verified: true);

        var act = () => _resolver.ResolveAsync(Info("attacker-oid", "victim@gmail.com", false), "Microsoft", null);

        await act.Should().ThrowAsync<OAuthSignInRefusedException>();
        victim.ExternalLogins.Should().BeEmpty();
        _users.Verify(u => u.UpdateUser(It.IsAny<User>()), Times.Never);
    }

    [Test]
    public async Task VerifiedEmail_ExistingAccountLinkedToAnotherIdentity_IsRefused()
    {
        AddUser("me@gmail.com", verified: true, externalId: "google-1", provider: "Google");

        var act = () => _resolver.ResolveAsync(Info("ms-9", "me@gmail.com", true), "Microsoft", null);

        await act.Should().ThrowAsync<OAuthSignInRefusedException>();
    }

    [Test]
    public async Task VerifiedEmail_VerifiedPasswordAccount_IsLinkedAndKeepsPassword()
    {
        var existing = AddUser("me@gmail.com", passwordHash: "PBKDF2:keep", verified: true);

        var (user, _) = await _resolver.ResolveAsync(Info("google-7", "me@gmail.com", true), "Google", null);

        user.Should().BeSameAs(existing);
        existing.ExternalLogins.Should().ContainSingle(l => l.Provider == "Google" && l.ProviderUserId == "google-7");
        existing.PasswordHash.Should().Be("PBKDF2:keep");
        _sessions.Verify(s => s.RevokeAllForUserAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Test]
    public async Task VerifiedEmail_UnverifiedPasswordAccount_LocksOutWhoeverSetThePassword()
    {
        // Pre-registration hijack: an attacker registered the victim's address with a password first
        var squatted = AddUser("victim@gmail.com", passwordHash: "PBKDF2:attackers", verified: false);

        var (user, _) = await _resolver.ResolveAsync(Info("google-real", "victim@gmail.com", true), "Google", null);

        user.Should().BeSameAs(squatted);
        squatted.PasswordHash.Should().StartWith(OAuthAccountResolver.UnusableHashPrefix);
        squatted.IsEmailVerified.Should().BeTrue();
        _sessions.Verify(s => s.RevokeAllForUserAsync(squatted.Id), Times.Once);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task NewEmail_CreatesAccountWithHonestVerificationFlag(bool providerVerified)
    {
        var (user, isNew) = await _resolver.ResolveAsync(Info("id-1", "fresh@example.com", providerVerified), "Google", CurrencyCode.MYR);

        isNew.Should().BeTrue();
        user.ExternalLogins.Should().ContainSingle(l => l.Provider == "Google" && l.ProviderUserId == "id-1");
        user.IsEmailVerified.Should().Be(providerVerified);
        user.PasswordHash.Should().StartWith(OAuthAccountResolver.UnusableHashPrefix);
    }

    [Test]
    public async Task MissingProviderId_IsRejected()
    {
        // Google's v2 userinfo returns "id"; reading "sub" used to give "", and every Google user would share it
        AddUser("someone@example.com", verified: true, externalId: "", provider: "Google");

        var act = () => _resolver.ResolveAsync(Info("", "other@example.com", true), "Google", null);

        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Test]
    public void UnusablePasswordHash_NeverVerifiesAndIsUniquePerAccount()
    {
        var passwords = new VoxSpend.Core.Services.PasswordService(
            _users.Object, new Mock<ICacheService>().Object, new Mock<IEmailSender>().Object, _sessions.Object,
            new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());

        var first = OAuthAccountResolver.CreateUnusablePasswordHash();
        var second = OAuthAccountResolver.CreateUnusablePasswordHash();

        first.Should().NotBe(second);
        passwords.VerifyPasswordHash(first, first).Should().BeFalse();
        passwords.VerifyPasswordHash(first.TrimStart('!'), first).Should().BeFalse();
        passwords.VerifyPasswordHash("anything", first).Should().BeFalse();
    }

    [TestCase("9188040d-6c67-4c5b-b112-36a304b66dad", "me@outlook.com", "me@outlook.com")]
    [TestCase("72f988bf-86f1-41af-91ab-2d7cd011db47", "me@contoso.com", null)]
    [TestCase(null, "me@outlook.com", null)]
    [TestCase("9188040d-6c67-4c5b-b112-36a304b66dad", null, null)]
    public void MicrosoftEmail_IsTrustedOnlyForPersonalAccounts(string? tenantId, string? idTokenEmail, string? expected)
    {
        var info = new MicrosoftUserInfo { TenantId = tenantId, IdTokenEmail = idTokenEmail, Mail = "spoofed@gmail.com" };

        info.VerifiedEmail.Should().Be(expected);
    }

    [Test]
    public async Task NewAccount_IsCreatedAndLinkedInsideOneTransaction()
    {
        var writesOutsideTransaction = 0;
        _users.Invocations.Clear();
        _users.Setup(u => u.UpdateUser(It.IsAny<User>()))
            .Callback(() => { if (!_inTransaction) writesOutsideTransaction++; })
            .ReturnsAsync(true);

        await _resolver.ResolveAsync(Info("google-new", "new@gmail.com", true), "Google", null);

        _users.Verify(u => u.ExecuteInTransactionAsync(It.IsAny<Func<Task<(User, bool)>>>()), Times.Once);
        writesOutsideTransaction.Should().Be(0);
    }

    [Test]
    public async Task NewAccount_WithAFreeName_UsesTheProviderName()
    {
        var (user, _) = await _resolver.ResolveAsync(Info("google-1", "a@gmail.com", true), "Google", null);

        user.Username.Should().Be("Someone");
    }

    [Test]
    public async Task NewAccount_WhoseNameIsTaken_GetsAUniqueUsernameInsteadOfFailing()
    {
        var first = AddUser("first@gmail.com");
        first.Username = "someone"; // taken regardless of case

        var (user, isNew) = await _resolver.ResolveAsync(Info("google-2", "second@gmail.com", true), "Google", null);

        isNew.Should().BeTrue();
        user.Username.Should().MatchRegex("^Someone-[0-9a-f]{4}$");
    }

    [TestCase(null)]
    [TestCase("   ")]
    public async Task NewAccount_WithoutAName_UsesTheEmailLocalPart(string? name)
    {
        var info = Info("google-3", "jane.doe@gmail.com", true);
        info.Name = name;

        var (user, _) = await _resolver.ResolveAsync(info, "Google", null);

        user.Username.Should().Be("jane.doe");
    }

    [Test]
    public async Task NewAccount_WithNeitherNameNorEmailLocalPart_IsCalledUser()
    {
        var info = Info("google-6", "@gmail.com", true);
        info.Name = null;

        var (user, _) = await _resolver.ResolveAsync(info, "Google", null);

        user.Username.Should().Be("user");
    }

    [Test]
    public async Task NewAccount_WithAVeryLongName_StaysWithinTheColumnLength()
    {
        var info = Info("google-4", "long@gmail.com", true);
        info.Name = new string('x', 150);
        AddUser("other@gmail.com").Username = new string('x', 95);

        var (user, _) = await _resolver.ResolveAsync(info, "Google", null);

        user.Username.Length.Should().BeLessThanOrEqualTo(100);
        user.Username.Should().StartWith(new string('x', 95) + "-");
    }

    [Test]
    public async Task NewAccount_WhenEveryShortSuffixIsTaken_FallsBackToAUniqueLongSuffix()
    {
        // Only the plain name and its "-xxxx" variants count as taken
        _users.Setup(u => u.IsUsernameTakenAsync(It.IsAny<string>()))
            .ReturnsAsync((string name) => name == "Someone" || System.Text.RegularExpressions.Regex.IsMatch(name, "^Someone-[0-9a-f]{4}$"));

        var (user, _) = await _resolver.ResolveAsync(Info("google-5", "busy@gmail.com", true), "Google", null);

        user.Username.Should().MatchRegex("^Someone-[0-9a-f]{32}$");
        _users.Verify(u => u.IsUsernameTakenAsync(It.IsAny<string>()), Times.Exactly(6));
    }

    private static DbUpdateException DbException(string sqlState) =>
        new("db error", new PostgresException("error", "ERROR", "ERROR", sqlState));

    [Test]
    public async Task ConcurrentFirstSignIn_CreateUserUniqueViolation_IsRefusedWithRetryMessage()
    {
        _users.Setup(u => u.CreateUserAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CurrencyCode?>()))
            .ThrowsAsync(DbException(PostgresErrorCodes.UniqueViolation));

        var act = () => _resolver.ResolveAsync(Info("google-race", "race@gmail.com", true), "Google", null);

        await act.Should().ThrowAsync<OAuthSignInRefusedException>().WithMessage("*try again*");
    }

    [Test]
    public async Task ConcurrentFirstSignIn_LinkUniqueViolation_IsRefusedWithRetryMessage()
    {
        // UserService.LinkExternalLoginAsync wraps the Postgres unique violation in InvalidOperationException.
        _users.Setup(u => u.LinkExternalLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("This Google account is already linked", DbException(PostgresErrorCodes.UniqueViolation)));

        var act = () => _resolver.ResolveAsync(Info("google-race", "race@gmail.com", true), "Google", null);

        await act.Should().ThrowAsync<OAuthSignInRefusedException>().WithMessage("*try again*");
    }

    [Test]
    public async Task NonUniqueDatabaseError_IsNotMaskedAsSignInRace()
    {
        _users.Setup(u => u.LinkExternalLoginAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(DbException(PostgresErrorCodes.ForeignKeyViolation));

        var act = () => _resolver.ResolveAsync(Info("google-err", "err@gmail.com", true), "Google", null);

        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [TestCase("PBKDF2:210000:salt:hash", true)]
    [TestCase("legacysalt:legacyhash", true)]
    [TestCase("DISABLED", false)]
    [TestCase(null, false)]
    [TestCase("", false)]
    public void HasUsablePassword_IsFalseOnlyForOAuthPlaceholders(string? hash, bool expected)
    {
        OAuthAccountResolver.HasUsablePassword(hash).Should().Be(expected);
        OAuthAccountResolver.HasUsablePassword(OAuthAccountResolver.CreateUnusablePasswordHash()).Should().BeFalse();
    }

    [Test]
    public void GoogleUserInfo_ReadsV2UserinfoFields()
    {
        var json = """{"id":"1234567890","email":"me@gmail.com","verified_email":true,"name":"Me"}""";

        var info = System.Text.Json.JsonSerializer.Deserialize<GoogleUserInfo>(json)!;

        info.Id.Should().Be("1234567890");
        info.VerifiedEmail.Should().BeTrue();
    }
}
