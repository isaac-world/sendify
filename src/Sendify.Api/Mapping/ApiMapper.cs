using Sendify.Application.Matching;
using Sendify.Application.Registration;
using Sendify.Application.Trips;
using Sendify.Domain.Entities;
using Sendify.Shared;

namespace Sendify.Api.Mapping;

internal static class ApiMapper
{
    public static TelegramAuthResponse Telegram(TelegramSessionResult result) =>
        result.Linked && result.Session is not null
            ? new TelegramAuthResponse(
                true,
                result.Session.AccessToken,
                result.Session.RefreshToken,
                result.Session.AccessTokenExpiresAt,
                result.Session.RefreshTokenExpiresAt,
                result.Session.UserId,
                result.Session.PhoneLast4)
            : new TelegramAuthResponse(false, null, null, null, null, null, null);

    public static TokenResponse Token(RegistrationSession session) => new(
        session.AccessToken,
        session.RefreshToken,
        session.AccessTokenExpiresAt,
        session.RefreshTokenExpiresAt,
        session.UserId,
        session.PhoneLast4);

    public static TripResponse Trip(TripDetails details) => Trip(details.Trip, details.TravelerPhoneLast4);

    public static TripResponse Trip(TripMatch match) => Trip(match.Trip, match.TravelerPhoneLast4);

    public static TripResponse Trip(Trip trip, string phoneLast4) => new(
        trip.Id,
        trip.TravelerId,
        trip.FromCity.Value,
        trip.FromCountry.Value,
        trip.ToCity.Value,
        trip.ToCountry.Value,
        trip.TravelDate,
        trip.AcceptedParcelTypes.Select(type => type.ToString()).ToArray(),
        trip.MaxWeight.Value,
        trip.Price.Amount,
        trip.Price.Currency,
        trip.Price.IsNegotiable,
        trip.ContactChannels.Select(channel => channel.ToString()).ToArray(),
        trip.Notes,
        trip.Status.Value.ToString(),
        trip.ExpiresAtUtc,
        phoneLast4);

    public static SendRequestResponse SendRequest(SendRequest request) => new(
        request.Id,
        request.SenderId,
        request.FromCity.Value,
        request.FromCountry.Value,
        request.ToCity.Value,
        request.ToCountry.Value,
        request.Deadline,
        request.ParcelType.ToString(),
        request.Weight.Value,
        request.Dimensions?.LengthCm,
        request.Dimensions?.WidthCm,
        request.Dimensions?.HeightCm,
        request.Notes,
        request.Status.Value.ToString());
}
