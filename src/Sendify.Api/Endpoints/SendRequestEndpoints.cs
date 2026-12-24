using System.Security.Claims;

using Sendify.Api.Http;
using Sendify.Api.Mapping;
using Sendify.Application.Localization;
using Sendify.Application.Matching;
using Sendify.Application.SendRequests;
using Sendify.Shared;

namespace Sendify.Api.Endpoints;

internal static class SendRequestEndpoints
{
    public static void Map(RouteGroupBuilder v1)
    {
        var requests = v1.MapGroup("/send-requests").WithTags("SendRequests");

        requests.MapPost("/", async (
            PostSendRequestBody request,
            ClaimsPrincipal user,
            PostSendRequestHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var senderId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(ToCommand(request, senderId), cancellationToken);
            if (result.IsFailure)
            {
                return ApiResults.Problem(result.Errors);
            }

            var body = ApiMapper.SendRequest(result.Value);
            return Results.Created($"/api/v1/send-requests/{body.Id}", body);
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidatedBody<PostSendRequestBody>>()
        .WithName("PostSendRequest");

        requests.MapPut("/{id:guid}/status", async (
            Guid id,
            ChangeSendRequestStatusRequest request,
            ClaimsPrincipal user,
            CloseSendRequestHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var actorId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(new CloseSendRequestCommand(id, actorId, request.Status), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ApiMapper.SendRequest(result.Value))
                : ApiResults.Problem(result.Errors);
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidatedBody<ChangeSendRequestStatusRequest>>()
        .WithName("ChangeSendRequestStatus");

        requests.MapGet("/", async (
            ClaimsPrincipal user,
            ListMySendRequestsHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var actorId);
            if (rejected is not null)
            {
                return rejected;
            }

            var owned = await handler.Handle(actorId, cancellationToken);
            return Results.Ok(owned.Select(ApiMapper.SendRequest).ToArray());
        })
        .RequireAuthorization()
        .WithName("ListMySendRequests");

        requests.MapGet("/{id:guid}", async (
            Guid id,
            GetSendRequestHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(id, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ApiMapper.SendRequest(result.Value))
                : ApiResults.Problem(result.Errors);
        })
        .AllowAnonymous()
        .WithName("GetSendRequest");

        requests.MapGet("/{id:guid}/matches", async (
            Guid id,
            ClaimsPrincipal user,
            ListSendRequestMatchesHandler handler,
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
                ? Results.Ok(result.Value.Select(ApiMapper.Trip).ToArray())
                : ApiResults.Problem(result.Errors);
        })
        .RequireAuthorization()
        .WithName("ListSendRequestMatches");
    }

    private static PostSendRequestCommand ToCommand(PostSendRequestBody request, Guid senderId) => new(
        senderId,
        request.FromCity,
        request.FromCountry,
        request.ToCity,
        request.ToCountry,
        request.Deadline,
        request.ParcelType,
        request.WeightKg,
        request.LengthCm,
        request.WidthCm,
        request.HeightCm,
        request.Notes);
}
