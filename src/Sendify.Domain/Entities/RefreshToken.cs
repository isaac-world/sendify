using System.Security.Cryptography;
using System.Text;

using Sendify.Domain.Common;

namespace Sendify.Domain.Entities;

public sealed class RefreshToken
{
    public const int RawByteLength = 32;

    private RefreshToken()
    {
        TokenHash = string.Empty;
    }

    private RefreshToken(Guid id, Guid userId, string tokenHash, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = createdAt.Add(AuthPolicy.RefreshTokenLifetime);
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string TokenHash { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTimeOffset now)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(ErrorCodes.UserRequired, nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new ArgumentException(ErrorCodes.RefreshTokenRequired, nameof(tokenHash));
        }

        return new RefreshToken(Guid.CreateVersion7(), userId, tokenHash, now);
    }

    public static string GenerateRawToken()
    {
        var encoded = Convert.ToBase64String(RandomNumberGenerator.GetBytes(RawByteLength));
        return encoded.TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static string Hash(string rawToken)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(bytes);
    }

    public void Revoke(DateTimeOffset now, Guid? replacedByTokenId)
    {
        if (RevokedAt is not null)
        {
            throw new InvalidOperationException(ErrorCodes.RefreshTokenAlreadyRevoked);
        }

        RevokedAt = now;
        ReplacedByTokenId = replacedByTokenId;
    }
}
