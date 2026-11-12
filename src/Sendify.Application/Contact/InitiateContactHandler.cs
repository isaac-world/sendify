using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;

namespace Sendify.Application.Contact;

public sealed record InitiateContactCommand(Guid SenderId, Guid TripId, Guid SendRequestId, string? Channel);

public sealed record ContactSession(Guid ContactEventId, string Deeplink, ContactChannel Channel);

public sealed class InitiateContactHandler
{
    private readonly IUserRepository _users;
    private readonly ITripRepository _trips;
    private readonly ISendRequestRepository _sendRequests;
    private readonly IContactEventRepository _contactEvents;
    private readonly ICityAliasRepository _aliases;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;
    private readonly MatchingService _matching;

    public InitiateContactHandler(
        IUserRepository users,
        ITripRepository trips,
        ISendRequestRepository sendRequests,
        IContactEventRepository contactEvents,
        ICityAliasRepository aliases,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text,
        MatchingService matching)
    {
        _users = users;
        _trips = trips;
        _sendRequests = sendRequests;
        _contactEvents = contactEvents;
        _aliases = aliases;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
        _matching = matching;
    }

    /// <summary>
    /// Logs a contact event and returns the deeplink for a channel the traveler offers.
    /// </summary>
    /// <param name="command">The sender, trip, send request, and chosen channel.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The event id and deeplink. Occupied or expired trips return status 422. A request that does not belong to the sender, or does not fit the trip, returns status 403.</returns>
    public async Task<AppResult<ContactSession>> Handle(
        InitiateContactCommand command,
        CancellationToken cancellationToken)
    {
        if (!DomainEnum.TryParse<ContactChannel>(command.Channel, out var channel))
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.ContactChannelInvalid, _text);
        }

        var trip = await _trips.GetByIdAsync(command.TripId, cancellationToken);
        if (trip is null)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.TripNotFound, _text);
        }

        var sendRequest = await _sendRequests.GetByIdAsync(command.SendRequestId, cancellationToken);
        if (sendRequest is null)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.SendRequestNotFound, _text);
        }

        if (sendRequest.SenderId != command.SenderId)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.ContactForbidden, _text);
        }

        if (!trip.Status.IsActive || trip.IsExpired(_clock.UtcNow))
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.ContactTripUnavailable, _text);
        }

        if (!trip.ContactChannels.Contains(channel))
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.ContactChannelNotOffered, _text);
        }

        if (!sendRequest.Status.IsOpen)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.SendRequestNotOpen, _text);
        }

        var aliases = await _aliases.ListAsync(cancellationToken);
        var decision = _matching.Evaluate(trip, sendRequest, CityCatalogue.FromAliases(aliases)).Value;
        var routeFailed = decision.FailedConditions.Any(condition =>
            condition is not MatchCondition.TripStatus and not MatchCondition.SendRequestStatus);
        if (routeFailed)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.ContactForbidden, _text);
        }

        var traveler = await _users.GetByIdAsync(trip.TravelerId, cancellationToken);
        if (traveler is null)
        {
            return ApplicationErrors.Fail<ContactSession>(ErrorCodes.TripTravelerNotFound, _text);
        }

        var link = ContactChannelDeeplinkService.Build(channel, traveler.PhoneNumber, traveler.Email);
        if (link.IsFailure)
        {
            return ApplicationErrors.FromDomain<ContactSession>(Result<ContactSession>.Fail(link.Errors), _text);
        }

        var recorded = ContactEvent.Record(
            command.SenderId,
            trip.TravelerId,
            trip.Id,
            sendRequest.Id,
            channel,
            _clock.UtcNow);
        if (recorded.IsFailure)
        {
            return ApplicationErrors.FromDomain<ContactSession>(Result<ContactSession>.Fail(recorded.Errors), _text);
        }

        await _contactEvents.AddAsync(recorded.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<ContactSession>.Ok(new ContactSession(recorded.Value.Id, link.Value, channel));
    }
}
