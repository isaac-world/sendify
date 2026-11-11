using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests.Support;

internal static class Samples
{
    public static readonly DateOnly Today = new(2026, 11, 11);
    public static readonly DateTimeOffset Now = new(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly TravelDate = new(2026, 12, 15);
    public static readonly DateOnly Deadline = new(2026, 12, 20);

    public static Trip Trip(
        string fromCity = "Tbilisi",
        string toCity = "Istanbul",
        DateOnly? travelDate = null,
        string parcelTypes = "Documents",
        decimal weight = 5m,
        TripState status = TripState.Active,
        bool negotiable = false,
        string? emailChannel = null,
        EmailAddress? email = null)
    {
        var channels = emailChannel is null ? new[] { "WhatsApp" } : new[] { "WhatsApp", emailChannel };
        var result = Domain.Entities.Trip.Post(
            Guid.CreateVersion7(),
            fromCity,
            "GE",
            toCity,
            "TR",
            travelDate ?? TravelDate,
            parcelTypes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            weight,
            negotiable ? null : 20m,
            negotiable ? null : "AZN",
            negotiable,
            channels,
            null,
            email,
            Today,
            Now);
        result.IsSuccess.Should().BeTrue(result.IsFailure ? string.Join(",", result.Errors.Select(error => error.Code)) : string.Empty);
        var trip = result.Value;
        if (status == TripState.Occupied)
        {
            trip.Deactivate(trip.TravelerId);
        }
        else if (status == TripState.Cancelled)
        {
            trip.Cancel(trip.TravelerId);
        }

        return trip;
    }

    public static SendRequest Request(
        string fromCity = "Tbilisi",
        string toCity = "Istanbul",
        DateOnly? deadline = null,
        string parcelType = "Documents",
        decimal weight = 2m,
        SendRequestState status = SendRequestState.Open,
        decimal? length = null,
        decimal? width = null,
        decimal? height = null)
    {
        var result = SendRequest.Post(
            Guid.CreateVersion7(),
            fromCity,
            "GE",
            toCity,
            "TR",
            deadline ?? Deadline,
            parcelType,
            weight,
            length,
            width,
            height,
            null,
            Today,
            Now);
        result.IsSuccess.Should().BeTrue(result.IsFailure ? string.Join(",", result.Errors.Select(error => error.Code)) : string.Empty);
        var request = result.Value;
        if (status == SendRequestState.Matched)
        {
            request.MarkMatched();
        }
        else if (status == SendRequestState.Closed)
        {
            request.Close();
        }

        return request;
    }

    public static MatchDecision Decide(Trip trip, SendRequest request, CityCatalogue? catalogue = null)
    {
        var result = new MatchingService().Evaluate(trip, request, catalogue ?? CityCatalogue.Empty);
        result.IsSuccess.Should().BeTrue();
        return result.Value;
    }
}
