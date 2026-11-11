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
    /// Verifies a registration code and creates the user plus access and refresh tokens.
    /// </summary>
    /// <param name="command">The phone number and the code the person entered.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The new user id and tokens, or a localised error when the code is expired, wrong, or locked.</returns>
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
        var existing = await _users.FindByPhoneAsync(phone.Value, cancellationToken);
        if (challenge is null)
        {
            return ApplicationErrors.Fail<RegistrationSession>(
                existing is null ? ErrorCodes.OtpNotFound : ErrorCodes.UserPhoneAlreadyRegistered,
                _text);
        }

        var status = challenge.Verify(command.Code, _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (status != OtpVerifyStatus.Success)
        {
            return ApplicationErrors.Fail<RegistrationSession>(CodeFor(status), _text);
        }

        if (existing is not null)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.UserPhoneAlreadyRegistered, _text);
        }

        var user = User.Register(phone.Value, _clock.UtcNow);
        if (user.IsFailure)
        {
            return ApplicationErrors.FromDomain<RegistrationSession>(Result<RegistrationSession>.Fail(user.Errors), _text);
        }

        var issuedAt = _clock.UtcNow;
        var accessExpiresAt = issuedAt.Add(AuthPolicy.AccessTokenLifetime);
        var accessToken = _accessTokens.Issue(user.Value.Id, user.Value.PhoneLast4, issuedAt, accessExpiresAt);
        var rawRefresh = RefreshToken.GenerateRawToken();
        var refresh = RefreshToken.Issue(user.Value.Id, RefreshToken.Hash(rawRefresh), issuedAt);

        try
        {
            await _users.AddAsync(user.Value, cancellationToken);
            await _refreshTokens.AddAsync(refresh, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicatePhoneException)
        {
            return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.UserPhoneAlreadyRegistered, _text);
        }

        return AppResult<RegistrationSession>.Ok(new RegistrationSession(
            user.Value.Id,
            user.Value.PhoneLast4,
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
