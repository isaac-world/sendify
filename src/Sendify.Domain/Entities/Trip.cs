using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Entities;

public sealed class Trip
{
#pragma warning disable IDE0044 // EF Core replaces these fields when it materialises a trip.
    private List<ParcelType> _acceptedParcelTypes = [];
    private List<ContactChannel> _contactChannels = [];
#pragma warning restore IDE0044

    private Trip()
    {
        FromCity = null!;
        ToCity = null!;
        FromCountry = null!;
        ToCountry = null!;
        MaxWeight = WeightKg.FromPersisted(1);
        Price = AskingPrice.Negotiable();
        Status = TripStatus.Active;
    }

    private Trip(
        Guid id,
        Guid travelerId,
        CityName fromCity,
        CountryCode fromCountry,
        CityName toCity,
        CountryCode toCountry,
        DateOnly travelDate,
        IReadOnlyList<ParcelType> parcelTypes,
        WeightKg maxWeight,
        AskingPrice price,
        IReadOnlyList<ContactChannel> contactChannels,
        string? notes,
        DateTimeOffset createdAt)
    {
        Id = id;
        TravelerId = travelerId;
        FromCity = fromCity;
        FromCountry = fromCountry;
        ToCity = toCity;
        ToCountry = toCountry;
        TravelDate = travelDate;
        _acceptedParcelTypes.AddRange(parcelTypes);
        MaxWeight = maxWeight;
        Price = price;
        _contactChannels.AddRange(contactChannels);
        Notes = notes;
        Status = TripStatus.Active;
        CreatedAt = createdAt;
        ExpiresAtUtc = TripExpiry.Compute(travelDate);
    }

    public Guid Id { get; private set; }

    public Guid TravelerId { get; private set; }

    public CityName FromCity { get; private set; }

    public CountryCode FromCountry { get; private set; }

    public CityName ToCity { get; private set; }

    public CountryCode ToCountry { get; private set; }

    public DateOnly TravelDate { get; private set; }

    public IReadOnlyList<ParcelType> AcceptedParcelTypes => _acceptedParcelTypes.AsReadOnly();

    public WeightKg MaxWeight { get; private set; }

    public AskingPrice Price { get; private set; }

    public IReadOnlyList<ContactChannel> ContactChannels => _contactChannels.AsReadOnly();

    public string? Notes { get; private set; }

    public TripStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public bool IsExpired(DateTimeOffset utcNow) => utcNow >= ExpiresAtUtc;

    public static Result<Trip> Post(
        Guid travelerId,
        string? fromCity,
        string? fromCountry,
        string? toCity,
        string? toCountry,
        DateOnly? travelDate,
        IReadOnlyCollection<string>? parcelTypes,
        decimal? maxWeightKg,
        decimal? priceAmount,
        string? priceCurrency,
        bool priceNegotiable,
        IReadOnlyCollection<string>? contactChannels,
        string? notes,
        EmailAddress? travelerEmail,
        DateOnly today,
        DateTimeOffset now)
    {
        var errors = new List<string>();
        if (travelerId == Guid.Empty)
        {
            errors.Add(ErrorCodes.TripTravelerRequired);
        }

        var departure = CityName.Create(fromCity);
        var destination = CityName.Create(toCity);
        Collect(departure, errors, ErrorCodes.TripFromCityRequired, ErrorCodes.CityTooLong);
        Collect(destination, errors, ErrorCodes.TripToCityRequired, ErrorCodes.CityTooLong);

        var fromCountryCode = CountryCode.Create(fromCountry, ErrorCodes.TripFromCountryRequired, ErrorCodes.TripCountryInvalid);
        var toCountryCode = CountryCode.Create(toCountry, ErrorCodes.TripToCountryRequired, ErrorCodes.TripCountryInvalid);
        Collect(fromCountryCode, errors);
        Collect(toCountryCode, errors);

        if (travelDate is null)
        {
            errors.Add(ErrorCodes.TripTravelDateRequired);
        }
        else if (travelDate.Value < today)
        {
            errors.Add(ErrorCodes.TripTravelDateInPast);
        }

        var parsedTypes = ParseMany<ParcelType>(parcelTypes, ErrorCodes.TripParcelTypesRequired, ErrorCodes.TripParcelTypeInvalid);
        Collect(parsedTypes, errors);

        var weight = WeightKg.Create(maxWeightKg, ErrorCodes.TripWeightRequired, ErrorCodes.TripWeightInvalid);
        Collect(weight, errors);

        AskingPrice? price = null;
        if (priceNegotiable)
        {
            price = AskingPrice.Negotiable();
        }
        else if (priceAmount is null)
        {
            errors.Add(ErrorCodes.TripPriceRequired);
        }
        else
        {
            var fixedPrice = AskingPrice.Fixed(priceAmount.Value, priceCurrency);
            if (fixedPrice.IsFailure)
            {
                errors.AddRange(fixedPrice.Errors.Select(error => error.Code));
            }
            else
            {
                price = fixedPrice.Value;
            }
        }

        var parsedChannels = ParseMany<ContactChannel>(
            contactChannels,
            ErrorCodes.TripContactChannelsRequired,
            ErrorCodes.TripContactChannelInvalid);
        Collect(parsedChannels, errors);
        if (parsedChannels.IsSuccess && parsedChannels.Value.Contains(ContactChannel.Email) && travelerEmail is null)
        {
            errors.Add(ErrorCodes.TripEmailRequired);
        }

        var normalisedNotes = OptionalNotes(notes, ErrorCodes.TripNotesTooLong);
        Collect(normalisedNotes, errors);

        if (errors.Count > 0
            || departure.IsFailure
            || destination.IsFailure
            || fromCountryCode.IsFailure
            || toCountryCode.IsFailure
            || travelDate is null
            || parsedTypes.IsFailure
            || weight.IsFailure
            || price is null
            || parsedChannels.IsFailure
            || normalisedNotes.IsFailure)
        {
            return Result<Trip>.Fail(errors.Distinct().ToArray());
        }

        return Result<Trip>.Ok(new Trip(
            Guid.CreateVersion7(),
            travelerId,
            departure.Value,
            fromCountryCode.Value,
            destination.Value,
            toCountryCode.Value,
            travelDate.Value,
            parsedTypes.Value.ToArray(),
            weight.Value,
            price,
            parsedChannels.Value.ToArray(),
            normalisedNotes.Value,
            now));
    }

    public void Deactivate(Guid actorId) => ChangeStatus(actorId, TripState.Occupied);

    public void Reactivate(Guid actorId) => ChangeStatus(actorId, TripState.Active);

    public void Cancel(Guid actorId) => ChangeStatus(actorId, TripState.Cancelled);

    private void ChangeStatus(Guid actorId, TripState next)
    {
        if (actorId != TravelerId)
        {
            throw new TripNotOwnerException();
        }

        Status = Status.TransitionTo(next);
    }

    private static void Collect<T>(Result<T> result, List<string> errors, string? requiredOverride = null, string? tooLongOverride = null)
    {
        if (result.IsSuccess)
        {
            return;
        }

        foreach (var error in result.Errors)
        {
            if (requiredOverride is not null && error.Code == ErrorCodes.CityRequired)
            {
                errors.Add(requiredOverride);
            }
            else if (tooLongOverride is not null && error.Code == ErrorCodes.CityTooLong)
            {
                errors.Add(tooLongOverride);
            }
            else
            {
                errors.Add(error.Code);
            }
        }
    }

    private static Result<IReadOnlyList<TEnum>> ParseMany<TEnum>(
        IReadOnlyCollection<string>? raw,
        string requiredCode,
        string invalidCode)
        where TEnum : struct, Enum
    {
        if (raw is null || raw.Count == 0)
        {
            return Result<IReadOnlyList<TEnum>>.Fail(requiredCode);
        }

        var values = new List<TEnum>();
        var invalid = false;
        foreach (var item in raw)
        {
            if (!DomainEnum.TryParse<TEnum>(item, out var parsed))
            {
                invalid = true;
                continue;
            }

            if (!values.Contains(parsed))
            {
                values.Add(parsed);
            }
        }

        if (invalid)
        {
            return Result<IReadOnlyList<TEnum>>.Fail(invalidCode);
        }

        return values.Count == 0
            ? Result<IReadOnlyList<TEnum>>.Fail(requiredCode)
            : Result<IReadOnlyList<TEnum>>.Ok(values);
    }

    private static Result<string?> OptionalNotes(string? notes, string tooLongCode)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return Result<string?>.Ok(null);
        }

        var trimmed = notes.Trim();
        return trimmed.Length > FieldLimits.NotesMaxLength
            ? Result<string?>.Fail(tooLongCode)
            : Result<string?>.Ok(trimmed);
    }
}
