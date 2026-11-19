using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Registration;

public sealed class VerifyRegistrationOtpHandler
{
    private readonly IUserRepository _users;
    private readonly IOtpChallengeRepository _challenges;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IAccessTokenIssuer _accessTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;

    public VerifyRegistrationOtpHandler(
        IUserRepository users,
        IOtpChallengeRepository challenges,
        IRefreshTokenRepository refreshTokens,
        IAccessTokenIssuer accessTokens,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text)
    {
        _users = users;
        _challenges = challenges;
        _refreshTokens = refreshTokens;
        _accessTokens = accessTokens;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
    }

    /// <summary>
    /// Verifies a code. A new phone creates the user. An existing phone signs in. Both receive new access and refresh tokens.
    /// </summary>
    /// <param name="command">The phone number and the code the person entered.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The user id and tokens. A missing, expired, wrong, or locked code returns a localised error. The success result does not say whether the account was just created.</returns>
    public async Task<AppResult<RegistrationSession>> Handle(
        VerifyRegistrationOtpCommand command,
        CancellationToken cancellationToken)
    {
        var phone = PhoneNumber.Parse(command.PhoneNumber);
        if (phone.IsFailure)
        {
            return ApplicationErrors.FromDomain<RegistrationSession>(Result<RegistrationSession>.Fail(phone.Errors), _text);
        }

        var challenge = await _challenges.FindLatestAsync(phone.Value, cancellationToken);
        if (challenge is null)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.OtpNotFound, _text);
        }

        var status = challenge.Verify(command.Code, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (status != OtpVerifyStatus.Success)
        {
            return ApplicationErrors.Fail<RegistrationSession>(CodeFor(status), _text);
        }

        var existing = await _users.FindByPhoneAsync(phone.Value, cancellationToken);
        if (existing is not null)
        {
            return await IssueSessionAsync(existing, cancellationToken);
        }

        var created = User.Register(phone.Value, _clock.UtcNow);
        if (created.IsFailure)
        {
            return ApplicationErrors.FromDomain<RegistrationSession>(Result<RegistrationSession>.Fail(created.Errors), _text);
        }

        try
        {
            await _users.AddAsync(created.Value, cancellationToken);
            return await IssueSessionAsync(created.Value, cancellationToken);
        }
        catch (DuplicatePhoneException)
        {
            var raced = await _users.FindByPhoneAsync(phone.Value, cancellationToken);
            if (raced is null)
            {
                return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.Unexpected, _text);
            }

            return await IssueSessionAsync(raced, cancellationToken);
        }
    }

    private async Task<AppResult<RegistrationSession>> IssueSessionAsync(User user, CancellationToken cancellationToken)
    {
        var issuedAt = _clock.UtcNow;
        var accessExpiresAt = issuedAt.Add(AuthPolicy.AccessTokenLifetime);
        var accessToken = _accessTokens.Issue(user.Id, user.PhoneLast4, issuedAt, accessExpiresAt);
        var rawRefresh = RefreshToken.GenerateRawToken();
        var refresh = RefreshToken.Issue(user.Id, RefreshToken.Hash(rawRefresh), issuedAt);
        await _refreshTokens.AddAsync(refresh, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<RegistrationSession>.Ok(new RegistrationSession(
            user.Id,
            user.PhoneLast4,
            accessToken,
            accessExpiresAt,
            rawRefresh,
            refresh.ExpiresAt));
    }

    private static string CodeFor(OtpVerifyStatus status) => status switch
    {
        OtpVerifyStatus.Expired => ErrorCodes.OtpExpired,
        OtpVerifyStatus.Incorrect => ErrorCodes.OtpIncorrect,
        OtpVerifyStatus.Locked => ErrorCodes.OtpLocked,
        OtpVerifyStatus.AlreadyUsed => ErrorCodes.OtpAlreadyUsed,
        _ => ErrorCodes.OtpIncorrect,
    };
}
