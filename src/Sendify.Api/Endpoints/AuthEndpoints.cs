using System.Security.Claims;

using FluentValidation;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

using Sendify.Api.Http;
using Sendify.Api.Mapping;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Registration;
using Sendify.Domain.Common;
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
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(
                new VerifyRegistrationOtpCommand(request.PhoneNumber, request.Code, request.InitData),
                cancellationToken);
            if (!result.IsSuccess)
            {
                return ApiResults.Problem(result.Errors);
            }

            RefreshTokenCookie.Set(httpContext, result.Value);
            return Results.Ok(ApiMapper.Token(result.Value));
        })
        .AllowAnonymous()
        .AddEndpointFilter<ValidatedBody<VerifyOtpRequest>>()
        .WithName("VerifyRegistrationOtp");

        auth.MapPost("/telegram", async (
            TelegramAuthRequest request,
            TelegramSessionHandler handler,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.Handle(new TelegramSessionCommand(request.InitData), cancellationToken);
            if (!result.IsSuccess)
            {
                return ApiResults.Problem(result.Errors);
            }

            if (result.Value.Linked && result.Value.Session is not null)
            {
                RefreshTokenCookie.Set(httpContext, result.Value.Session);
            }

            return Results.Ok(ApiMapper.Telegram(result.Value));
        })
        .AllowAnonymous()
        .AddEndpointFilter<ValidatedBody<TelegramAuthRequest>>()
        .WithName("SignInWithTelegram");

        auth.MapPost("/refresh", async (
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RefreshSessionRequest? request,
            RotateRefreshTokenHandler handler,
            IValidator<RefreshSessionRequest> validator,
            IErrorText text,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var refreshToken = await ResolveRefreshTokenAsync(request, validator, httpContext, text, cancellationToken);
            if (refreshToken.Problem is not null)
            {
                return refreshToken.Problem;
            }

            var result = await handler.Handle(new RefreshSessionCommand(refreshToken.Value), cancellationToken);
            if (!result.IsSuccess)
            {
                return ApiResults.Problem(result.Errors);
            }

            RefreshTokenCookie.Set(httpContext, result.Value);
            return Results.Ok(ApiMapper.Token(result.Value));
        })
        .AllowAnonymous()
        .WithName("RefreshSession");

        auth.MapPost("/logout", async (
            ClaimsPrincipal user,
            LogoutHandler handler,
            IErrorText text,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var rejected = Actor.Require(user, text, out var userId);
            if (rejected is not null)
            {
                return rejected;
            }

            var result = await handler.Handle(new LogoutCommand(userId), cancellationToken);
            if (!result.IsSuccess)
            {
                return ApiResults.Problem(result.Errors);
            }

            RefreshTokenCookie.Clear(httpContext);
            return Results.NoContent();
        })
        .RequireAuthorization()
        .WithName("Logout");
    }

    private static async Task<(string? Value, IResult? Problem)> ResolveRefreshTokenAsync(
        RefreshSessionRequest? request,
        IValidator<RefreshSessionRequest> validator,
        HttpContext httpContext,
        IErrorText text,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request?.RefreshToken))
        {
            var validation = await validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                var errors = validation.Errors
                    .Select(failure => new ApplicationError(
                        string.IsNullOrWhiteSpace(failure.ErrorCode) ? ErrorCodes.RequestInvalid : failure.ErrorCode,
                        failure.ErrorMessage,
                        HttpStatus.BadRequest))
                    .ToArray();
                return (null, ApiResults.Problem(errors));
            }

            return (request.RefreshToken, null);
        }

        var cookie = RefreshTokenCookie.Read(httpContext);
        if (!string.IsNullOrWhiteSpace(cookie))
        {
            return (cookie, null);
        }

        return (null, ApiResults.Problem([ApplicationErrors.From(ErrorCodes.RefreshTokenRequired, text)]));
    }
}
