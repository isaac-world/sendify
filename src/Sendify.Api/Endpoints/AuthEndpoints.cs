using System.Security.Claims;

using Sendify.Api.Http;
using Sendify.Api.Mapping;
using Sendify.Application.Localization;
using Sendify.Application.Registration;
using Sendify.Shared;

namespace Sendify.Api.Endpoints;

internal static class AuthEndpoints
{
    public static void Map(RouteGroupBuilder v1)
    {
        var auth = v1.MapGroup("/auth").WithTags("Auth");

        auth.MapPost("/otp/send", async (
            SendOtpRequest request,
            RequestRegistrationOtpHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(new RequestRegistrationOtpCommand(request.PhoneNumber), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(new SendOtpResponse(result.Value.ExpiresAt))
                : ApiResults.Problem(result.Errors);
        })
        .AllowAnonymous()
        .AddEndpointFilter<ValidatedBody<SendOtpRequest>>()
        .WithName("SendRegistrationOtp");

        auth.MapPost("/otp/verify", async (
            VerifyOtpRequest request,
            VerifyRegistrationOtpHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(new VerifyRegistrationOtpCommand(request.PhoneNumber, request.Code), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ApiMapper.Token(result.Value))
                : ApiResults.Problem(result.Errors);
        })
        .AllowAnonymous()
        .AddEndpointFilter<ValidatedBody<VerifyOtpRequest>>()
        .WithName("VerifyRegistrationOtp");

        auth.MapPost("/refresh", async (
            RefreshSessionRequest request,
            RotateRefreshTokenHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(new RefreshSessionCommand(request.RefreshToken), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(ApiMapper.Token(result.Value))
                : ApiResults.Problem(result.Errors);
        })
        .AllowAnonymous()
        .AddEndpointFilter<ValidatedBody<RefreshSessionRequest>>()
        .WithName("RefreshSession");

        auth.MapPost("/logout", async (
            ClaimsPrincipal user,
            LogoutHandler handler,
            IErrorText text,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var userId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(new LogoutCommand(userId), cancellationToken);
            return result.IsSuccess ? Results.NoContent() : ApiResults.Problem(result.Errors);
        })
        .RequireAuthorization()
        .WithName("Logout");
    }
}
