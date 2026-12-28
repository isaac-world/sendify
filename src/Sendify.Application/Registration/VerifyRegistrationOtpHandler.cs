using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Telegram;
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
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;
    private readonly SessionIssuer _sessions;
    private readonly ITelegramInitDataVerifier _telegram;

    public VerifyRegistrationOtpHandler(
        IUserRepository users,
        IOtpChallengeRepository challenges,
        IRefreshTokenRepository refreshTokens,
        IAccessTokenIssuer accessTokens,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text,
        ITelegramInitDataVerifier telegram)
    {
        _users = users;
        _challenges = challenges;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
        _sessions = new SessionIssuer(refreshTokens, accessTokens, unitOfWork, clock);
        _telegram = telegram;
    }

    /// <summary>
    /// Verifies a code. A new phone creates the user. An existing phone signs in. Both receive new access and refresh tokens.
    /// When initData is present it is verified again and the Telegram user id is linked to the signed-in account.
    /// </summary>
    /// <param name="command">The phone number, the code the person entered, and optional Telegram initData.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The user id and tokens. A missing, expired, wrong, or locked code returns a localised error. The success result does not say whether the account was just created.</returns>
    public async Task<AppResult<RegistrationSession>> Handle(
        VerifyRegistrationOtpCommand command,
        CancellationToken cancellationToken)
    {
        VerifiedTelegramUser? telegramUser = null;
        if (!string.IsNullOrWhiteSpace(command.InitData))
        {
            var verified = _telegram.Verify(command.InitData);
            if (verified.IsFailure)
            {
                return AppResult<RegistrationSession>.Fail(verified.Errors);
            }

            telegramUser = verified.Value;
        }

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
            return await CompleteAsync(existing, telegramUser, cancellationToken);
        }

        var created = User.Register(phone.Value, _clock.UtcNow);
        if (created.IsFailure)
        {
            return ApplicationErrors.FromDomain<RegistrationSession>(Result<RegistrationSession>.Fail(created.Errors), _text);
        }

        try
        {
            await _users.AddAsync(created.Value, cancellationToken);
            return await CompleteAsync(created.Value, telegramUser, cancellationToken);
        }
        catch (DuplicatePhoneException)
        {
            var raced = await _users.FindByPhoneAsync(phone.Value, cancellationToken);
            if (raced is null)
            {
                return ApplicationErrors.Fail<RegistrationSession>(ErrorCodes.Unexpected, _text);
            }

            return await CompleteAsync(raced, telegramUser, cancellationToken);
        }
    }

    private async Task<AppResult<RegistrationSession>> CompleteAsync(
        User user,
        VerifiedTelegramUser? telegramUser,
        CancellationToken cancellationToken)
    {
        if (telegramUser is not null)
        {
            var linked = await LinkTelegramAsync(user, telegramUser.TelegramUserId, cancellationToken);
            if (linked.IsFailure)
            {
                return AppResult<RegistrationSession>.Fail(linked.Errors);
            }
        }

        var session = await _sessions.IssueAsync(user, cancellationToken);
        return AppResult<RegistrationSession>.Ok(session);
    }

    private async Task<AppResult<bool>> LinkTelegramAsync(
        User user,
        long telegramUserId,
        CancellationToken cancellationToken)
    {
        var owner = await _users.FindByTelegramUserIdAsync(telegramUserId, cancellationToken);
        if (owner is not null && owner.Id != user.Id)
        {
            return ApplicationErrors.Fail<bool>(ErrorCodes.TelegramAlreadyLinked, _text);
        }

        var linked = user.LinkTelegram(telegramUserId);
        if (linked.IsFailure)
        {
            return ApplicationErrors.FromDomain<bool>(Result<bool>.Fail(linked.Errors), _text);
        }

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return AppResult<bool>.Ok(true);
        }
        catch (DuplicateTelegramUserException)
        {
            return ApplicationErrors.Fail<bool>(ErrorCodes.TelegramAlreadyLinked, _text);
        }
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
