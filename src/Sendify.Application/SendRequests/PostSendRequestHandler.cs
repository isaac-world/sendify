using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;

namespace Sendify.Application.SendRequests;

public sealed record PostSendRequestCommand(
    Guid SenderId,
    string? FromCity,
    string? FromCountry,
    string? ToCity,
    string? ToCountry,
    DateOnly? Deadline,
    string? ParcelType,
    decimal? WeightKg,
    decimal? LengthCm,
    decimal? WidthCm,
    decimal? HeightCm,
    string? Notes);

public sealed class PostSendRequestHandler
{
    private readonly IUserRepository _users;
    private readonly ISendRequestRepository _sendRequests;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;

    public PostSendRequestHandler(
        IUserRepository users,
        ISendRequestRepository sendRequests,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text)
    {
        _users = users;
        _sendRequests = sendRequests;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
    }

    /// <summary>
    /// Posts a sender parcel request and stores cities in their normalised form.
    /// </summary>
    /// <param name="command">Route, deadline, parcel type, weight, and optional dimensions.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The open send request, or the validation errors for missing and invalid fields.</returns>
    public async Task<AppResult<SendRequest>> Handle(PostSendRequestCommand command, CancellationToken cancellationToken)
    {
        var sender = await _users.GetByIdAsync(command.SenderId, cancellationToken);
        if (sender is null)
        {
            return ApplicationErrors.Fail<SendRequest>(ErrorCodes.SendRequestSenderNotFound, _text);
        }

        var posted = SendRequest.Post(
            command.SenderId,
            command.FromCity,
            command.FromCountry,
            command.ToCity,
            command.ToCountry,
            command.Deadline,
            command.ParcelType,
            command.WeightKg,
            command.LengthCm,
            command.WidthCm,
            command.HeightCm,
            command.Notes,
            BakuTime.Today(_clock.UtcNow),
            _clock.UtcNow);
        if (posted.IsFailure)
        {
            return ApplicationErrors.FromDomain(posted, _text);
        }

        await _sendRequests.AddAsync(posted.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<SendRequest>.Ok(posted.Value);
    }
}
