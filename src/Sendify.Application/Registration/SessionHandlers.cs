using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;

namespace Sendify.Application.Registration;

public sealed record RefreshSessionCommand(string? RefreshToken);

public sealed record LogoutCommand(Guid UserId);

public sealed class RotateRefreshTokenHandler
{
    private readonly IUserRepository _users;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IAccessTokenIssuer _accessTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;

    public RotateRefreshTokenHandler(
        IUserRepository users,
        IRefreshTokenRepository refreshTokens,
        IAccessTokenIssuer accessTokens,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text)
    {
        _users = users;
        _refreshTokens = refreshTokens;
        _accessTokens = accessTokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
    }

    /// <summary>
    /// Rotates a refresh token: the presented token is revoked and a new pair is issued.
    /// Presenting a token that was already rotated revokes every remaining token for that user.
    /// </summary>
    /// <param name="command">The raw refresh token from the client.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>A new access token and refresh token. An unknown, expired, or reused token returns status 401.</returns>
    public async Task<AppResult<RegistrationSession>> Handle(
        RefreshSessionCommand command,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenRequired, _text);
        }

        var stored = await _refreshTokens.FindByHashAsync(RefreshToken.Hash(command.RefreshToken), cancellationToken);
        if (stored is null)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenInvalid, _text);
        }

        if (stored.RevokedAt is not null)
        {
            if (stored.ReplacedByTokenId is not null)
            {
                await RevokeActiveAsync(stored.UserId, cancellationToken);
                return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenReused, _text);
            }

            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenInvalid, _text);
        }

        var now = _clock.UtcNow;
        if (now >= stored.ExpiresAt)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenExpired, _text);
        }

        var user = await _users.GetByIdAsync(stored.UserId, cancellationToken);
        if (user is null)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.RefreshTokenInvalid, _text);
        }

        var rawRefresh = RefreshToken.GenerateRawToken();
        var next = RefreshToken.Issue(user.Id, RefreshToken.Hash(rawRefresh), now);
        stored.Revoke(now, next.Id);
        await _refreshTokens.AddAsync(next, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var accessExpiresAt = now.Add(AuthPolicy.AccessTokenLifetime);
        var accessToken = _accessTokens.Issue(user.Id, user.PhoneLast4, now, accessExpiresAt);
        return AppResult<RegistrationSession>.Ok(new RegistrationSession(
            user.Id,
            user.PhoneLast4,
            accessToken,
            accessExpiresAt,
            rawRefresh,
            next.ExpiresAt));
    }

    private async Task RevokeActiveAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var tokens = await _refreshTokens.ListForUserAsync(userId, cancellationToken);
        foreach (var token in tokens)
        {
            if (token.RevokedAt is null)
            {
                token.Revoke(now, null);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed class LogoutHandler
{
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public LogoutHandler(IRefreshTokenRepository refreshTokens, IUnitOfWork unitOfWork, IClock clock)
    {
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// Revokes every active refresh token for the user.
    /// </summary>
    /// <param name="command">The authenticated user.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>Success after the tokens are revoked. A user with no tokens still succeeds.</returns>
    public async Task<AppResult<bool>> Handle(LogoutCommand command, CancellationToken cancellationToken)
    {
        var now = _clock.UtcNow;
        var tokens = await _refreshTokens.ListForUserAsync(command.UserId, cancellationToken);
        foreach (var token in tokens)
        {
            if (token.RevokedAt is null)
            {
                token.Revoke(now, null);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<bool>.Ok(true);
    }
}
