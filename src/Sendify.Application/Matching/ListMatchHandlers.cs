using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;

namespace Sendify.Application.Matching;

public sealed record TripMatch(Trip Trip, string TravelerPhoneLast4);

public sealed class ListSendRequestMatchesHandler
{
    private readonly ISendRequestRepository _sendRequests;
    private readonly ITripRepository _trips;
    private readonly IUserRepository _users;
    private readonly ICityAliasRepository _aliases;
    private readonly IClock _clock;
    private readonly IErrorText _text;
    private readonly MatchingService _matching;

    public ListSendRequestMatchesHandler(
        ISendRequestRepository sendRequests,
        ITripRepository trips,
        IUserRepository users,
        ICityAliasRepository aliases,
        IClock clock,
        IErrorText text,
        MatchingService matching)
    {
        _sendRequests = sendRequests;
        _trips = trips;
        _users = users;
        _aliases = aliases;
        _clock = clock;
        _text = text;
        _matching = matching;
    }

    /// <summary>
    /// Lists active trips that satisfy all seven matching conditions for one send request.
    /// Trips past <c>expires_at</c> are excluded. Results are ordered by travel date, then id.
    /// </summary>
    /// <param name="sendRequestId">The send request to match.</param>
    /// <param name="actorId">The authenticated user. Must own the send request.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The matching trips. A missing request returns status 404. Another user's request returns status 403. A condition mismatch returns an empty list.</returns>
    public async Task<AppResult<IReadOnlyList<TripMatch>>> Handle(
        Guid sendRequestId,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var sendRequest = await _sendRequests.GetByIdAsync(sendRequestId, cancellationToken);
        if (sendRequest is null)
        {
            return ApplicationErrors.Fail<IReadOnlyList<TripMatch>>(ErrorCodes.SendRequestNotFound, _text);
        }

        if (sendRequest.SenderId != actorId)
        {
            return ApplicationErrors.Fail<IReadOnlyList<TripMatch>>(ErrorCodes.SendRequestNotOwner, _text);
        }

        var now = _clock.UtcNow;
        var catalogue = CityCatalogue.FromAliases(await _aliases.ListAsync(cancellationToken));
        var candidates = await _trips.ListMatchCandidatesAsync(now, cancellationToken);
        var matched = candidates
            .Where(trip => !trip.IsExpired(now) && _matching.Evaluate(trip, sendRequest, catalogue).Value.IsMatch)
            .OrderBy(trip => trip.TravelDate)
            .ThenBy(trip => trip.Id)
            .ToArray();

        var phoneLast4 = new Dictionary<Guid, string>();
        var views = new List<TripMatch>(matched.Length);
        foreach (var trip in matched)
        {
            if (!phoneLast4.TryGetValue(trip.TravelerId, out var last4))
            {
                var traveler = await _users.GetByIdAsync(trip.TravelerId, cancellationToken);
                last4 = traveler?.PhoneLast4 ?? string.Empty;
                phoneLast4.Add(trip.TravelerId, last4);
            }

            views.Add(new TripMatch(trip, last4));
        }

        return AppResult<IReadOnlyList<TripMatch>>.Ok(views);
    }
}

public sealed class ListTripMatchesHandler
{
    private readonly ITripRepository _trips;
    private readonly ISendRequestRepository _sendRequests;
    private readonly ICityAliasRepository _aliases;
    private readonly IClock _clock;
    private readonly IErrorText _text;
    private readonly MatchingService _matching;

    public ListTripMatchesHandler(
        ITripRepository trips,
        ISendRequestRepository sendRequests,
        ICityAliasRepository aliases,
        IClock clock,
        IErrorText text,
        MatchingService matching)
    {
        _trips = trips;
        _sendRequests = sendRequests;
        _aliases = aliases;
        _clock = clock;
        _text = text;
        _matching = matching;
    }

    /// <summary>
    /// Lists open send requests that satisfy all seven matching conditions for one trip.
    /// An expired trip matches nothing. Results are ordered by deadline, then id.
    /// </summary>
    /// <param name="tripId">The trip to match.</param>
    /// <param name="actorId">The authenticated user. Must own the trip.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The matching send requests. A missing trip returns status 404. A cancelled trip owned by someone else returns status 404. Another user's trip returns status 403. A condition mismatch returns an empty list.</returns>
    public async Task<AppResult<IReadOnlyList<SendRequest>>> Handle(
        Guid tripId,
        Guid actorId,
        CancellationToken cancellationToken)
    {
        var trip = await _trips.GetByIdAsync(tripId, cancellationToken);
        if (trip is null || (trip.Status.Value == TripState.Cancelled && trip.TravelerId != actorId))
        {
            return ApplicationErrors.Fail<IReadOnlyList<SendRequest>>(ErrorCodes.TripNotFound, _text);
        }

        if (trip.TravelerId != actorId)
        {
            return ApplicationErrors.Fail<IReadOnlyList<SendRequest>>(ErrorCodes.TripNotOwner, _text);
        }

        var now = _clock.UtcNow;
        if (trip.IsExpired(now) || !trip.Status.IsActive)
        {
            return AppResult<IReadOnlyList<SendRequest>>.Ok([]);
        }

        var catalogue = CityCatalogue.FromAliases(await _aliases.ListAsync(cancellationToken));
        var candidates = await _sendRequests.ListMatchCandidatesAsync(cancellationToken);
        var matched = candidates
            .Where(sendRequest => _matching.Evaluate(trip, sendRequest, catalogue).Value.IsMatch)
            .OrderBy(sendRequest => sendRequest.Deadline)
            .ThenBy(sendRequest => sendRequest.Id)
            .ToArray();
        return AppResult<IReadOnlyList<SendRequest>>.Ok(matched);
    }
}
