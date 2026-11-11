using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Registration;

public sealed class RequestRegistrationOtpHandler
{
    private readonly IUserRepository _users;
    private readonly IOtpChallengeRepository _challenges;
    private readonly IOtpSender _sender;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;
    private readonly OtpIssuer _issuer;

    public RequestRegistrationOtpHandler(
        IUserRepository users,
        IOtpChallengeRepository challenges,
        IOtpSender sender,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text,
        OtpIssuer issuer)
    {
        _users = users;
        _challenges = challenges;
        _sender = sender;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
        _issuer = issuer;
    }

    /// <summary>
    /// Issues a 6-digit registration code for a phone number that is not yet registered.
    /// </summary>
    /// <param name="command">The phone number to register.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The challenge id and expiry. The plaintext code is only sent through <see cref="IOtpSender"/>.</returns>
    public async Task<AppResult<OtpRequestReceipt>> Handle(
        RequestRegistrationOtpCommand command,
        CancellationToken cancellationToken)
    {
        var phone = PhoneNumber.Parse(command.PhoneNumber);
        if (phone.IsFailure)
        {
            return ApplicationErrors.FromDomain<OtpRequestReceipt>(Result<OtpRequestReceipt>.Fail(phone.Errors), _text);
        }

        var existing = await _users.FindByPhoneAsync(phone.Value, cancellationToken);
        if (existing is not null)
        {
            return ApplicationErrors.Fail<OtpRequestReceipt>(ErrorCodes.UserPhoneAlreadyRegistered, _text);
        }

        var since = _clock.UtcNow.Subtract(OtpPolicy.SendWindow);
        var sent = await _challenges.CountCreatedSinceAsync(phone.Value, since, cancellationToken);
        if (sent >= OtpPolicy.MaxSendsPerWindow)
        {
            return ApplicationErrors.Fail<OtpRequestReceipt>(ErrorCodes.OtpRateLimited, _text);
        }

        var issued = _issuer.Issue(phone.Value, _clock.UtcNow);
        await _challenges.AddAsync(issued.Challenge, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await _sender.SendAsync(phone.Value, issued.Code, cancellationToken);
        return AppResult<OtpRequestReceipt>.Ok(new OtpRequestReceipt(issued.Challenge.Id, issued.Challenge.ExpiresAt));
    }
}
