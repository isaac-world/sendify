using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;

namespace Sendify.Application.Trips;

public sealed record TripDetails(Trip Trip, string TravelerPhoneLast4);

public sealed class GetTripHandler
{
    private readonly ITripRepository _trips;
    private readonly IUserRepository _users;
    private readonly IErrorText _text;

    public GetTripHandler(ITripRepository trips, IUserRepository users, IErrorText text)
    {
        _trips = trips;
        _users = users;
        _text = text;
    }

    /// <summary>
    /// Loads a trip that is still visible. Cancelled trips are reported as not found.
    /// </summary>
    /// <param name="tripId">The trip identifier.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The trip and the traveler's last 4 phone digits. A missing or cancelled trip returns status 404.</returns>
    public async Task<AppResult<TripDetails>> Handle(Guid tripId, CancellationToken cancellationToken)
    {
        var trip = await _trips.GetByIdAsync(tripId, cancellationToken);
        if (trip is null || trip.Status.Value == TripState.Cancelled)
        {
            return ApplicationErrors.Fail<TripDetails>(ErrorCodes.TripNotFound, _text);
        }

        var traveler = await _users.GetByIdAsync(trip.TravelerId, cancellationToken);
        return AppResult<TripDetails>.Ok(new TripDetails(trip, traveler?.PhoneLast4 ?? string.Empty));
    }
}

public sealed class ListMyTripsHandler
{
    private readonly ITripRepository _trips;

    public ListMyTripsHandler(ITripRepository trips) => _trips = trips;

    /// <summary>
    /// Lists every trip owned by the signed-in traveler, including occupied, cancelled, and expired trips.
    /// Results are ordered by travel date descending, then id ascending.
    /// </summary>
    /// <param name="travelerId">The authenticated traveler. Only that traveler's trips are returned.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The traveler's trips. An empty list is returned when the traveler has posted none.</returns>
    public Task<IReadOnlyList<Trip>> Handle(Guid travelerId, CancellationToken cancellationToken) =>
        _trips.ListByTravelerAsync(travelerId, cancellationToken);
}
