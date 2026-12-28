using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;

namespace Sendify.Application.Registration;

public sealed class SessionIssuer
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IAccessTokenIssuer _accessTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public SessionIssuer(
        IRefreshTokenRepository refreshTokens,
        IAccessTokenIssuer accessTokens,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _refreshTokens = refreshTokens;
        _accessTokens = accessTokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<RegistrationSession> IssueAsync(User user, CancellationToken cancellationToken)
    {
        var issuedAt = _clock.UtcNow;
        var accessExpiresAt = issuedAt.Add(AuthPolicy.AccessTokenLifetime);
        var accessToken = _accessTokens.Issue(user.Id, user.PhoneLast4, issuedAt, accessExpiresAt);
        var rawRefresh = RefreshToken.GenerateRawToken();
        var refresh = RefreshToken.Issue(user.Id, RefreshToken.Hash(rawRefresh), issuedAt);
        await _refreshTokens.AddAsync(refresh, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return new RegistrationSession(
            user.Id,
            user.PhoneLast4,
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refresh.ExpiresAt);
    }
}
