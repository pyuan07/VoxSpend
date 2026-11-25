using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using System.Security.Cryptography;
using System.Text;
using VoxSpend.Core.Interfaces;
using VoxSpend.Core.Services;

namespace VoxSpend.Tests.Unit.Services;

[TestFixture]
public class PasswordHashingTests
{
    private PasswordService _service = null!;

    [SetUp]
    public void Setup()
    {
        _service = new PasswordService(
            new Mock<IUserService>().Object,
            new Mock<ICacheService>().Object,
            new Mock<IEmailSender>().Object,
            new Mock<IRefreshTokenService>().Object,
            new ConfigurationBuilder().Build());
    }

    [Test]
    public void CreatePasswordHash_UsesSaltedPbkdf2Format()
    {
        var first = _service.CreatePasswordHash("Password123!");
        var second = _service.CreatePasswordHash("Password123!");

        first.Split(':').Should().HaveCount(4).And.StartWith("PBKDF2");
        first.Should().NotBe(second, "each hash gets a fresh random salt");
        _service.NeedsRehash(first).Should().BeFalse();
    }

    [Test]
    public void VerifyPasswordHash_Pbkdf2_AcceptsCorrectAndRejectsWrongPassword()
    {
        var hash = _service.CreatePasswordHash("Password123!");

        _service.VerifyPasswordHash("Password123!", hash).Should().BeTrue();
        _service.VerifyPasswordHash("password123!", hash).Should().BeFalse();
    }

    [Test]
    public void VerifyPasswordHash_LegacyHmac_StillVerifiesButNeedsRehash()
    {
        using var hmac = new HMACSHA512();
        var legacy = Convert.ToBase64String(hmac.Key) + ":" +
                     Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes("Password123!")));

        _service.VerifyPasswordHash("Password123!", legacy).Should().BeTrue();
        _service.VerifyPasswordHash("Wrong123!", legacy).Should().BeFalse();
        _service.NeedsRehash(legacy).Should().BeTrue();
    }

    [Test]
    public void NeedsRehash_LowerIterationCount_ReturnsTrue()
    {
        var parts = _service.CreatePasswordHash("Password123!").Split(':');
        parts[1] = "1000";

        _service.NeedsRehash(string.Join(':', parts)).Should().BeTrue();
    }

    [TestCase("")]
    [TestCase("not-a-hash")]
    [TestCase("PBKDF2:abc:c2FsdA==:aGFzaA==")]
    [TestCase("PBKDF2:210000:!!notbase64!!:aGFzaA==")]
    [TestCase("!!notbase64!!:aGFzaA==")]
    [TestCase("$2a$11$abcdefghijklmnopqrstuv")]
    public void VerifyPasswordHash_MalformedStoredValue_ReturnsFalse(string stored)
    {
        _service.VerifyPasswordHash("Password123!", stored).Should().BeFalse();
    }
}
