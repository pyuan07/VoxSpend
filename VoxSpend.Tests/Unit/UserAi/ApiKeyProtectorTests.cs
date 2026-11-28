using System.Security.Cryptography;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using VoxSpend.Core.Services.UserAi;

namespace VoxSpend.Tests.Unit.UserAi;

/// <summary>
/// Scenario: a user's own AI key is stored encrypted. Only this server (with its key) can read it back,
/// and a stored value moved to another user or provider row does not decrypt.
/// </summary>
[TestFixture]
public class ApiKeyProtectorTests
{
    private static readonly string Key = Convert.ToBase64String(Enumerable.Range(1, 32).Select(i => (byte)i).ToArray());

    private static AesGcmApiKeyProtector Create(string? key) =>
        new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [AesGcmApiKeyProtector.ConfigKey] = key })
            .Build());

    [Test]
    public void RoundTrip_ReturnsTheKey_AndDoesNotStoreItInPlainText()
    {
        var protector = Create(Key);

        var stored = protector.Protect("sk-secret-123456", "ctx");

        stored.Should().StartWith("v1.").And.NotContain("sk-secret");
        protector.Unprotect(stored, "ctx").Should().Be("sk-secret-123456");
    }

    [Test]
    public void SameKeyTwice_GivesDifferentCiphertexts()
    {
        var protector = Create(Key);
        protector.Protect("same", "ctx").Should().NotBe(protector.Protect("same", "ctx"));
    }

    [Test]
    public void OtherContext_DoesNotDecrypt()
    {
        var protector = Create(Key);
        var stored = protector.Protect("sk-secret", "user-a:openai");

        var act = () => protector.Unprotect(stored, "user-b:openai");

        act.Should().Throw<CryptographicException>();
    }

    [Test]
    public void OtherServerKey_DoesNotDecrypt()
    {
        var stored = Create(Key).Protect("sk-secret", "ctx");
        var otherKey = Convert.ToBase64String(new byte[32]);

        var act = () => Create(otherKey).Unprotect(stored, "ctx");

        act.Should().Throw<CryptographicException>();
    }

    [Test]
    public void TamperedValue_DoesNotDecrypt()
    {
        var protector = Create(Key);
        var stored = protector.Protect("sk-secret", "ctx");
        var bytes = Convert.FromBase64String(stored[3..]);
        bytes[^1] ^= 0xFF;

        var act = () => protector.Unprotect("v1." + Convert.ToBase64String(bytes), "ctx");

        act.Should().Throw<CryptographicException>();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("${API_KEY_ENCRYPTION_KEY}")]
    [TestCase("PLACEHOLDER_KEY")]
    [TestCase("bm90LTMyLWJ5dGVz")]
    [TestCase("not base64 !!")]
    public void MissingOrInvalidKey_IsNotConfigured(string? key)
    {
        Create(key).IsConfigured.Should().BeFalse();
    }
}
