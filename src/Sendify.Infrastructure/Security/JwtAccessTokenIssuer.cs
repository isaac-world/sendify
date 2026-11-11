using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Microsoft.IdentityModel.Tokens;

using Sendify.Application.Abstractions;

namespace Sendify.Infrastructure.Security;

public sealed class JwtAccessTokenIssuer : IAccessTokenIssuer
{
    public const string TokenIssuer = "sendify";
    public const string Audience = "sendify-web";
    public const string PhoneLast4Claim = "phone_last4";

    private readonly SymmetricSecurityKey _key;

    public JwtAccessTokenIssuer(SendifyCryptoKeys keys) =>
        _key = new SymmetricSecurityKey(keys.JwtSigningKey);

    /// <summary>
    /// Issues an HMAC-SHA256 JWT whose expiry is the timestamp supplied by the caller.
    /// </summary>
    /// <param name="userId">User identifier stored in the subject claim.</param>
    /// <param name="phoneLast4">Last four digits of the phone number. The full number is not included.</param>
    /// <param name="issuedAt">Issue time.</param>
    /// <param name="expiresAt">Expiry time.</param>
    /// <returns>The compact JWT.</returns>
    public string Issue(Guid userId, string phoneLast4, DateTimeOffset issuedAt, DateTimeOffset expiresAt)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString("D")),
            new Claim(PhoneLast4Claim, phoneLast4),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.CreateVersion7().ToString("D")),
        };

        var token = new JwtSecurityToken(
            issuer: TokenIssuer,
            audience: Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(_key, SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
