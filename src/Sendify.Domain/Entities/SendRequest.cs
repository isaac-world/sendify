using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Entities;

public sealed class SendRequest
{
    private SendRequest()
    {
        FromCity = null!;
        ToCity = null!;
        FromCountry = null!;
        ToCountry = null!;
        Weight = WeightKg.FromPersisted(1);
        Status = SendRequestStatus.Open;
    }

    private SendRequest(
        Guid id,
        Guid senderId,
        CityName fromCity,
        CountryCode fromCountry,
        CityName toCity,
        CountryCode toCountry,
        DateOnly deadline,
        ParcelType parcelType,
        WeightKg weight,
        ParcelDimensions? dimensions,
        string? notes,
        DateTimeOffset createdAt)
    {
        Id = id;
        SenderId = senderId;
        FromCity = fromCity;
        FromCountry = fromCountry;
        ToCity = toCity;
        ToCountry = toCountry;
        Deadline = deadline;
        ParcelType = parcelType;
        Weight = weight;
        Dimensions = dimensions;
        Notes = notes;
        Status = SendRequestStatus.Open;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid SenderId { get; private set; }

    public CityName FromCity { get; private set; }

    public CountryCode FromCountry { get; private set; }

    public CityName ToCity { get; private set; }

    public CountryCode ToCountry { get; private set; }

    public DateOnly Deadline { get; private set; }

    public ParcelType ParcelType { get; private set; }

    public WeightKg Weight { get; private set; }

    public ParcelDimensions? Dimensions { get; private set; }

    public string? Notes { get; private set; }

    public SendRequestStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Result<SendRequest> Post(
        Guid senderId,
        string? fromCity,
        string? fromCountry,
        string? toCity,
        string? toCountry,
        DateOnly? deadline,
        string? parcelType,
        decimal? weightKg,
        decimal? lengthCm,
        decimal? widthCm,
        decimal? heightCm,
        string? notes,
        DateOnly today,
        DateTimeOffset now)
    {
        var errors = new List<string>();
        if (senderId == Guid.Empty)
        {
            errors.Add(ErrorCodes.SendRequestSenderRequired);
        }

        var origin = CityName.Create(fromCity);
        var destination = CityName.Create(toCity);
        CollectCity(origin, errors, ErrorCodes.SendRequestFromCityRequired);
        CollectCity(destination, errors, ErrorCodes.SendRequestToCityRequired);

        var fromCountryCode = CountryCode.Create(
            fromCountry,
            ErrorCodes.SendRequestFromCountryRequired,
            ErrorCodes.SendRequestCountryInvalid);
        var toCountryCode = CountryCode.Create(
            toCountry,
            ErrorCodes.SendRequestToCountryRequired,
            ErrorCodes.SendRequestCountryInvalid);
        Collect(fromCountryCode, errors);
        Collect(toCountryCode, errors);

        if (deadline is null)
        {
            errors.Add(ErrorCodes.SendRequestDeadlineRequired);
        }
        else if (deadline.Value < today)
        {
            errors.Add(ErrorCodes.SendRequestDeadlineInPast);
        }

        ParcelType parsedType = default;
        if (string.IsNullOrWhiteSpace(parcelType))
        {
            errors.Add(ErrorCodes.SendRequestParcelTypeRequired);
        }
        else if (!DomainEnum.TryParse<ParcelType>(parcelType, out parsedType))
        {
            errors.Add(ErrorCodes.SendRequestParcelTypeInvalid);
        }

        var weight = WeightKg.Create(weightKg, ErrorCodes.SendRequestWeightRequired, ErrorCodes.SendRequestWeightInvalid);
        Collect(weight, errors);

        ParcelDimensions? dimensions = null;
        var anyDimension = lengthCm is not null || widthCm is not null || heightCm is not null;
        if (anyDimension)
        {
            if (lengthCm is null || widthCm is null || heightCm is null)
            {
                errors.Add(ErrorCodes.SendRequestDimensionsInvalid);
            }
            else
            {
                var created = ParcelDimensions.Create(lengthCm.Value, widthCm.Value, heightCm.Value);
                if (created.IsFailure)
                {
                    errors.AddRange(created.Errors.Select(error => error.Code));
                }
                else
                {
                    dimensions = created.Value;
                }
            }
        }

        string? normalisedNotes = null;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            var trimmed = notes.Trim();
            if (trimmed.Length > FieldLimits.NotesMaxLength)
            {
                errors.Add(ErrorCodes.SendRequestNotesTooLong);
            }
            else
            {
                normalisedNotes = trimmed;
            }
        }

        var typeMissing = string.IsNullOrWhiteSpace(parcelType) || !DomainEnum.TryParse<ParcelType>(parcelType, out _);
        if (errors.Count > 0
            || origin.IsFailure
            || destination.IsFailure
            || fromCountryCode.IsFailure
            || toCountryCode.IsFailure
            || deadline is null
            || typeMissing
            || weight.IsFailure)
        {
            return Result<SendRequest>.Fail(errors.Distinct().ToArray());
        }

        return Result<SendRequest>.Ok(new SendRequest(
            Guid.CreateVersion7(),
            senderId,
            origin.Value,
            fromCountryCode.Value,
            destination.Value,
            toCountryCode.Value,
            deadline.Value,
            parsedType,
            weight.Value,
            dimensions,
            normalisedNotes,
            now));
    }

    public void MarkMatched() => Status = Status.MarkMatched();

    public void Close() => Status = Status.Close();

    private static void Collect<T>(Result<T> result, List<string> errors)
    {
        if (result.IsFailure)
        {
            errors.AddRange(result.Errors.Select(error => error.Code));
        }
    }

    private static void CollectCity(Result<CityName> result, List<string> errors, string requiredCode)
    {
        if (result.IsSuccess)
        {
            return;
        }

        foreach (var error in result.Errors)
        {
            errors.Add(error.Code == ErrorCodes.CityRequired ? requiredCode : error.Code);
        }
    }
}
