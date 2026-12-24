using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Sendify.Api.Http;
using Sendify.Api.Mapping;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Matching;
using Sendify.Application.Trips;
using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Infrastructure.Security;
using Sendify.Shared;

namespace Sendify.Api.Endpoints;

internal static class TripEndpoints
{
    public static void Map(RouteGroupBuilder v1)
    {
        var trips = v1.MapGroup("/trips").WithTags("Trips");

        trips.MapPost("/", async (
            PostTripBody request,
            ClaimsPrincipal user,
            PostTripHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var travelerId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(ToCommand(request, travelerId), cancellationToken);
            if (result.IsFailure)
            {
                return ApiResults.Problem(result.Errors);
            }

            var last4 = user.FindFirstValue(JwtAccessTokenIssuer.PhoneLast4Claim) ?? string.Empty;
            var body = ApiMapper.Trip(result.Value, last4);
            return Results.Created($"/api/v1/trips/{body.Id}", body);
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidatedBody<PostTripBody>>()
        .WithName("PostTrip");

        trips.MapPut("/{id:guid}/status", async (
            Guid id,
            ChangeTripStatusRequest request,
            ClaimsPrincipal user,
            ChangeTripStatusHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var actorId);
            if (rejected is not null)
            {
                return rejected;
            }

            var change = ToChange(request.Status);
            if (change is null)
            {
                return ApiResults.Problem([ApplicationErrors.From(ErrorCodes.TripStatusChangeInvalid, text)]);
            }

            var result = await handler.Handle(new ChangeTripStatusCommand(id, actorId, change.Value), cancellationToken);
            if (result.IsFailure)
            {
                return ApiResults.Problem(result.Errors);
            }

            var last4 = user.FindFirstValue(JwtAccessTokenIssuer.PhoneLast4Claim) ?? string.Empty;
            return Results.Ok(ApiMapper.Trip(result.Value, last4));
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidatedBody<ChangeTripStatusRequest>>()
        .WithName("ChangeTripStatus");

        trips.MapGet("/", async (
            ClaimsPrincipal user,
            ListMyTripsHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var actorId);
            if (rejected is not null)
            {
                return rejected;
            }

            var tripsOwned = await handler.Handle(actorId, cancellationToken);
            var last4 = user.FindFirstValue(JwtAccessTokenIssuer.PhoneLast4Claim) ?? string.Empty;
            return Results.Ok(tripsOwned.Select(trip => ApiMapper.Trip(trip, last4)).ToArray());
        })
        .RequireAuthorization()
        .WithName("ListMyTrips");

        trips.MapGet("/{id:guid}", async (
            Guid id,
            GetTripHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ApiMapper.Trip(result.Value))
                : ApiResults.Problem(result.Errors);
        })
        .AllowAnonymous()
        .WithName("GetTrip");

        trips.MapGet("/{id:guid}/matches", async (
            Guid id,
            ClaimsPrincipal user,
            ListTripMatchesHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var actorId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(id, actorId, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value.Select(ApiMapper.SendRequest).ToArray())
                : ApiResults.Problem(result.Errors);
        })
        .RequireAuthorization()
        .WithName("ListTripMatches");
    }

    private static PostTripCommand ToCommand(PostTripBody request, Guid travelerId) => new(
        travelerId,
        request.FromCity,
        request.FromCountry,
        request.ToCity,
        request.ToCountry,
        request.TravelDate,
        request.AcceptedParcelTypes,
        request.MaxWeightKg,
        request.PriceAmount,
        request.PriceCurrency,
        request.PriceNegotiable,
        request.ContactChannels,
        request.Notes,
        request.Email);

    private static TripStatusChange? ToChange(string? status)
    {
        if (!DomainEnum.TryParse<TripState>(status, out var state))
        {
            return null;
        }

        return state switch
        {
            TripState.Active => TripStatusChange.Reactivate,
            TripState.Occupied => TripStatusChange.Deactivate,
            TripState.Cancelled => TripStatusChange.Cancel,
            _ => null,
        };
    }
}
