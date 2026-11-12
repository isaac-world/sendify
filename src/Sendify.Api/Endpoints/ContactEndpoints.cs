using System.Security.Claims;

using Sendify.Api.Http;
using Sendify.Application.Contact;
using Sendify.Application.Localization;
using Sendify.Shared;

namespace Sendify.Api.Endpoints;

internal static class ContactEndpoints
{
    public static void Map(RouteGroupBuilder v1)
    {
        v1.MapPost("/contact-events", async (
            CreateContactEventRequest request,
            ClaimsPrincipal user,
            InitiateContactHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var senderId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(
                new InitiateContactCommand(senderId, request.TripId!.Value, request.SendRequestId!.Value, request.Channel),
                cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/v1/contact-events/{result.Value.ContactEventId}", new ContactEventResponse(
                    result.Value.ContactEventId,
                    result.Value.Channel.ToString(),
                    result.Value.Deeplink))
                : ApiResults.Problem(result.Errors);
        })
        .RequireAuthorization()
        .AddEndpointFilter<ValidatedBody<CreateContactEventRequest>>()
        .WithTags("Contact")
        .WithName("CreateContactEvent");
    }
}
