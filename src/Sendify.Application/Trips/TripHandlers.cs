using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Exceptions;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Trips;

public enum TripStatusChange
{
    Deactivate,
    Reactivate,
    Cancel,
}

public sealed record PostTripCommand(
    Guid TravelerId,
    string? FromCity,
    string? FromCountry,
    string? ToCity,
    string? ToCountry,
    DateOnly? TravelDate,
    IReadOnlyCollection<string>? ParcelTypes,
    decimal? MaxWeightKg,
    decimal? PriceAmount,
    string? PriceCurrency,
    bool PriceNegotiable,
    IReadOnlyCollection<string>? ContactChannels,
    string? Notes,
    string? Email);

public sealed record ChangeTripStatusCommand(Guid TripId, Guid ActorId, TripStatusChange Change);

public sealed class PostTripHandler
{
    private readonly IUserRepository _users;
    private readonly ITripRepository _trips;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly IErrorText _text;

    public PostTripHandler(
        IUserRepository users,
        ITripRepository trips,
        IUnitOfWork unitOfWork,
        IClock clock,
        IErrorText text)
    {
        _users = users;
        _trips = trips;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _text = text;
    }

    /// <summary>
    /// Posts a traveler trip and stores cities in their normalised form.
    /// </summary>
    /// <param name="command">Route, date, capacity, price, and contact channels.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The active trip, or the validation errors for missing and invalid fields.</returns>
    public async Task<AppResult<Trip>> Handle(PostTripCommand command, CancellationToken cancellationToken)
    {
        var traveler = await _users.GetByIdAsync(command.TravelerId, cancellationToken);
        if (traveler is null)
        {
            return ApplicationErrors.Fail<Trip>(ErrorCodes.TripTravelerNotFound, _text);
        }

        EmailAddress? email = traveler.Email;
        if (!string.IsNullOrWhiteSpace(command.Email))
        {
            var parsed = EmailAddress.Create(command.Email);
            if (parsed.IsFailure)
            {
                return ApplicationErrors.FromDomain<Trip>(Result<Trip>.Fail(parsed.Errors), _text);
            }

            email = parsed.Value;
        }

        var posted = Trip.Post(
            command.TravelerId,
            command.FromCity,
            command.FromCountry,
            command.ToCity,
            command.ToCountry,
            command.TravelDate,
            command.ParcelTypes,
            command.MaxWeightKg,
            command.PriceAmount,
            command.PriceCurrency,
            command.PriceNegotiable,
            command.ContactChannels,
            command.Notes,
            email,
            BakuTime.Today(_clock.UtcNow),
            _clock.UtcNow);
        if (posted.IsFailure)
        {
            return ApplicationErrors.FromDomain(posted, _text);
        }

        if (email is not null && traveler.Email != email)
        {
            traveler.SetEmail(email.Value);
        }

        await _trips.AddAsync(posted.Value, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<Trip>.Ok(posted.Value);
    }
}

public sealed class ChangeTripStatusHandler
{
    private readonly ITripRepository _trips;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IErrorText _text;

    public ChangeTripStatusHandler(ITripRepository trips, IUnitOfWork unitOfWork, IErrorText text)
    {
        _trips = trips;
        _unitOfWork = unitOfWork;
        _text = text;
    }

    /// <summary>
    /// Applies a traveler-owned status transition: deactivate, reactivate, or cancel.
    /// </summary>
    /// <param name="command">The trip, the acting user, and the requested change.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>The updated trip, or an error when the actor is not the owner or the transition is invalid.</returns>
    public async Task<AppResult<Trip>> Handle(ChangeTripStatusCommand command, CancellationToken cancellationToken)
    {
        var trip = await _trips.GetByIdAsync(command.TripId, cancellationToken);
        if (trip is null)
        {
            return ApplicationErrors.Fail<Trip>(ErrorCodes.TripNotFound, _text);
        }

        try
        {
            switch (command.Change)
            {
                case TripStatusChange.Deactivate:
                    trip.Deactivate(command.ActorId);
                    break;
                case TripStatusChange.Reactivate:
                    trip.Reactivate(command.ActorId);
                    break;
                case TripStatusChange.Cancel:
                    trip.Cancel(command.ActorId);
                    break;
                default:
                    return ApplicationErrors.Fail<Trip>(ErrorCodes.TripStatusChangeInvalid, _text);
            }
        }
        catch (InvalidTripStatusTransitionException)
        {
            return ApplicationErrors.Fail<Trip>(ErrorCodes.TripInvalidStatusTransition, _text);
        }
        catch (TripNotOwnerException)
        {
            return ApplicationErrors.Fail<Trip>(ErrorCodes.TripNotOwner, _text);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return AppResult<Trip>.Ok(trip);
    }
}
