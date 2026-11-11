using System.Security.Cryptography;
using System.Text;

namespace Sendify.Infrastructure.Security;

public interface ISecretProtector
{
    string Encrypt(string plaintext, string purpose);

    string Decrypt(string payload, string purpose);

    byte[] LookupHmac(string plaintext, string purpose);
}

public static class SecretPurpose
{
    public const string Phone = "sendify.phone";
    public const string PhoneLookup = "sendify.phone.lookup";
    public const string OtpCode = "sendify.otp.code";
}

public static class CryptoErrors
{
    public const string KeyMustBe32Bytes = "crypto.key_must_be_32_bytes";
    public const string PayloadInvalid = "crypto.payload_invalid";
}

public sealed class SendifyCryptoKeys
{
    public SendifyCryptoKeys(byte[] phoneEncryptionKey, byte[] phoneLookupKey, byte[] jwtSigningKey)
    {
        PhoneEncryptionKey = Require(phoneEncryptionKey, nameof(phoneEncryptionKey));
        PhoneLookupKey = Require(phoneLookupKey, nameof(phoneLookupKey));
        JwtSigningKey = Require(jwtSigningKey, nameof(jwtSigningKey));
    }

    public byte[] PhoneEncryptionKey { get; }

    public byte[] PhoneLookupKey { get; }

    public byte[] JwtSigningKey { get; }

    public static SendifyCryptoKeys FromBase64(string phoneEncryptionKey, string phoneLookupKey, string jwtSigningKey) =>
        new(
            Convert.FromBase64String(phoneEncryptionKey),
            Convert.FromBase64String(phoneLookupKey),
            Convert.FromBase64String(jwtSigningKey));

    private static byte[] Require(byte[] key, string name)
    {
        if (key.Length != 32)
        {
            throw new ArgumentException(CryptoErrors.KeyMustBe32Bytes, name);
        }

        return key.ToArray();
    }
}

public static class DesignTimeCryptoKeys
{
    public static SendifyCryptoKeys Create() => new(
        Encoding.ASCII.GetBytes("0123456789abcdef0123456789abcdef"),
        Encoding.ASCII.GetBytes("abcdef0123456789abcdef0123456789"),
        Encoding.ASCII.GetBytes("fedcba9876543210fedcba9876543210"));
}

public sealed class AesGcmSecretProtector : ISecretProtector
{
    private const byte Version = 1;
    private readonly byte[] _encryptionKey;
    private readonly byte[] _lookupKey;

    public AesGcmSecretProtector(SendifyCryptoKeys keys)
    {
        _encryptionKey = keys.PhoneEncryptionKey;
        _lookupKey = keys.PhoneLookupKey;
    }

    public string Encrypt(string plaintext, string purpose)
    {
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plainBytes.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(_encryptionKey, tag.Length);
        aes.Encrypt(nonce, plainBytes, cipher, tag, Encoding.UTF8.GetBytes(purpose));

        var payload = new byte[1 + nonce.Length + tag.Length + cipher.Length];
        payload[0] = Version;
        nonce.CopyTo(payload.AsSpan(1));
        tag.CopyTo(payload.AsSpan(1 + nonce.Length));
        cipher.CopyTo(payload.AsSpan(1 + nonce.Length + tag.Length));
        return Convert.ToBase64String(payload);
    }

    public string Decrypt(string payload, string purpose)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(payload);
        }
        catch (FormatException exception)
        {
            throw new CryptographicException(CryptoErrors.PayloadInvalid, exception);
        }

        if (bytes.Length < 1 + 12 + 16 || bytes[0] != Version)
        {
            throw new CryptographicException(CryptoErrors.PayloadInvalid);
        }

        var nonce = bytes.AsSpan(1, 12);
        var tag = bytes.AsSpan(13, 16);
        var cipher = bytes.AsSpan(29);
        var plain = new byte[cipher.Length];
        using var aes = new AesGcm(_encryptionKey, tag.Length);
        aes.Decrypt(nonce, cipher, tag, plain, Encoding.UTF8.GetBytes(purpose));
        return Encoding.UTF8.GetString(plain);
    }

    public byte[] LookupHmac(string plaintext, string purpose)
    {
        using var hmac = new HMACSHA256(_lookupKey);
        return hmac.ComputeHash(Encoding.UTF8.GetBytes(purpose + "\n" + plaintext));
    }
}
