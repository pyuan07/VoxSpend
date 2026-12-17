using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace VoxSpend.Core.Services.UserAi
{
    /// <summary>Encrypts users' own API keys before they are stored.</summary>
    public interface IApiKeyProtector
    {
        /// <summary>False when <c>ApiKeyEncryption:Key</c> is not set: users can't save their own keys then.</summary>
        bool IsConfigured { get; }

        /// <param name="context">Binds the ciphertext to its owner (user id + provider), so a stored value copied to another row won't decrypt.</param>
        string Protect(string plaintext, string context);

        /// <exception cref="CryptographicException">Wrong key, wrong context or tampered value.</exception>
        string Unprotect(string protectedValue, string context);
    }

    /// <summary>
    /// AES-256-GCM with the base64 key in <c>ApiKeyEncryption:Key</c> (env <c>ApiKeyEncryption__Key</c>; generate with
    /// <c>openssl rand -base64 32</c>). Stored format: <c>v1.</c> + base64(nonce | tag | ciphertext).
    /// Optional <c>ApiKeyEncryption:PreviousKeys</c> (comma-separated string or config array) allows seamless decryption
    /// during key rotation while <see cref="Protect"/> always encrypts with the active primary key.
    /// </summary>
    public sealed class AesGcmApiKeyProtector : IApiKeyProtector
    {
        public const string ConfigKey = "ApiKeyEncryption:Key";
        public const string PreviousKeysConfigKey = "ApiKeyEncryption:PreviousKeys";
        private const string Prefix = "v1.";
        private const int NonceSize = 12;
        private const int TagSize = 16;

        private readonly byte[]? _key;
        private readonly byte[][] _previousKeys;

        public AesGcmApiKeyProtector(IConfiguration configuration)
        {
            _key = ParseKey(configuration[ConfigKey]);
            _previousKeys = ParsePreviousKeys(configuration);
        }

        public bool IsConfigured => _key != null;

        private static byte[][] ParsePreviousKeys(IConfiguration configuration)
        {
            var rawValues = new List<string?>();
            var csv = configuration[PreviousKeysConfigKey];
            if (!string.IsNullOrWhiteSpace(csv))
                rawValues.AddRange(csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

            foreach (var child in configuration.GetSection(PreviousKeysConfigKey).GetChildren())
            {
                if (!string.IsNullOrWhiteSpace(child.Value))
                    rawValues.Add(child.Value);
            }

            var keys = new List<byte[]>();
            foreach (var raw in rawValues)
            {
                var parsed = ParseKey(raw);
                if (parsed != null)
                    keys.Add(parsed);
            }
            return keys.ToArray();
        }

        /// <summary>The 32-byte key, or null when <paramref name="value"/> is empty, a placeholder or not 32 bytes of base64.</summary>
        public static byte[]? ParseKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value) || value.StartsWith("PLACEHOLDER", StringComparison.OrdinalIgnoreCase) || value.Contains("${"))
                return null;
            try
            {
                var bytes = Convert.FromBase64String(value.Trim());
                return bytes.Length == 32 ? bytes : null;
            }
            catch (FormatException)
            {
                return null;
            }
        }

        public string Protect(string plaintext, string context)
        {
            var key = _key ?? throw new InvalidOperationException("ApiKeyEncryption:Key is not configured.");
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var plain = Encoding.UTF8.GetBytes(plaintext);
            var cipher = new byte[plain.Length];
            var tag = new byte[TagSize];

            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plain, cipher, tag, Encoding.UTF8.GetBytes(context));

            var output = new byte[NonceSize + TagSize + cipher.Length];
            nonce.CopyTo(output, 0);
            tag.CopyTo(output, NonceSize);
            cipher.CopyTo(output, NonceSize + TagSize);
            return Prefix + Convert.ToBase64String(output);
        }

        public string Unprotect(string protectedValue, string context)
        {
            var key = _key ?? throw new CryptographicException("ApiKeyEncryption:Key is not configured.");
            if (string.IsNullOrEmpty(protectedValue) || !protectedValue.StartsWith(Prefix, StringComparison.Ordinal))
                throw new CryptographicException("Unknown protected value format.");

            byte[] data;
            try
            {
                data = Convert.FromBase64String(protectedValue[Prefix.Length..]);
            }
            catch (FormatException ex)
            {
                throw new CryptographicException("Protected value is not valid base64.", ex);
            }
            if (data.Length < NonceSize + TagSize)
                throw new CryptographicException("Protected value is too short.");

            var nonce = data.AsSpan(0, NonceSize);
            var tag = data.AsSpan(NonceSize, TagSize);
            var cipher = data.AsSpan(NonceSize + TagSize);
            var plain = new byte[cipher.Length];
            var aad = Encoding.UTF8.GetBytes(context);

            try
            {
                using var aes = new AesGcm(key, TagSize);
                aes.Decrypt(nonce, cipher, tag, plain, aad);
                return Encoding.UTF8.GetString(plain);
            }
            catch (CryptographicException) when (_previousKeys.Length > 0)
            {
                foreach (var previousKey in _previousKeys)
                {
                    try
                    {
                        using var previousAes = new AesGcm(previousKey, TagSize);
                        previousAes.Decrypt(nonce, cipher, tag, plain, aad);
                        return Encoding.UTF8.GetString(plain);
                    }
                    catch (CryptographicException)
                    {
                        // Try remaining previous keys before failing.
                    }
                }

                throw;
            }
        }
    }
}
