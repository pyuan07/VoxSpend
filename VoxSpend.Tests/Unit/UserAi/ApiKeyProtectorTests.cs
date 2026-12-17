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

    [Test]
    public void PreviousKeys_CsvAndArray_DecryptRotatedCiphertext_WhileProtectUsesPrimaryKey()
    {
        var oldKey = Convert.ToBase64String(Enumerable.Range(10, 32).Select(i => (byte)i).ToArray());
        var newKey = Convert.ToBase64String(Enumerable.Range(50, 32).Select(i => (byte)i).ToArray());
        var thirdKey = Convert.ToBase64String(Enumerable.Range(90, 32).Select(i => (byte)i).ToArray());

        var oldCipher = Create(oldKey).Protect("sk-rotated", "user:openai");
        var unrelatedCipher = Create(thirdKey).Protect("sk-other", "user:openai");

        var csvProtector = new AesGcmApiKeyProtector(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AesGcmApiKeyProtector.ConfigKey] = newKey,
                [AesGcmApiKeyProtector.PreviousKeysConfigKey] = $"PLACEHOLDER_IGNORE, {oldKey}"
            })
            .Build());

        csvProtector.Unprotect(oldCipher, "user:openai").Should().Be("sk-rotated");

        var arrayProtector = new AesGcmApiKeyProtector(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [AesGcmApiKeyProtector.ConfigKey] = newKey,
                [$"{AesGcmApiKeyProtector.PreviousKeysConfigKey}:0"] = oldKey
            })
            .Build());

        arrayProtector.Unprotect(oldCipher, "user:openai").Should().Be("sk-rotated");

        var newlyEncrypted = csvProtector.Protect("sk-fresh", "user:openai");
        Create(newKey).Unprotect(newlyEncrypted, "user:openai").Should().Be("sk-fresh");

        var wrongContext = () => csvProtector.Unprotect(oldCipher, "other-user:openai");
        wrongContext.Should().Throw<CryptographicException>();

        var unknownKey = () => csvProtector.Unprotect(unrelatedCipher, "user:openai");
        unknownKey.Should().Throw<CryptographicException>();
    }
}
