using System.Net.Mime;
using System.Text.Json;

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using Sendify.Api.Http;
using Sendify.Api.Otp;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Shared;

namespace Sendify.Api.Hosting;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var text = httpContext.RequestServices.GetRequiredService<IErrorText>();
        if (exception is OtpDeliveryUnavailableException)
        {
            logger.LogWarning("OTP delivery is not configured.");
            await WriteAsync(httpContext, ApplicationErrors.From(ErrorCodes.OtpDeliveryUnavailable, text), cancellationToken);
            return true;
        }

        logger.LogError(exception, "Unhandled API exception {ExceptionType}.", exception.GetType().Name);
        var unexpected = ApplicationErrors.From(ErrorCodes.Unexpected, text);
        await WriteAsync(httpContext, unexpected, cancellationToken);
        return true;
    }

    private static async Task WriteAsync(HttpContext httpContext, ApplicationError error, CancellationToken cancellationToken)
    {
        if (httpContext.Response.HasStarted)
        {
            return;
        }

        httpContext.Response.StatusCode = error.StatusCode;
        var body = new ApiProblem(error.Code, error.Message, error.StatusCode, [new ApiError(error.Code, error.Message)]);
        await httpContext.Response.WriteAsJsonAsync(
            body,
            JsonSerializerOptions.Web,
            MediaTypeNames.Application.ProblemJson,
            cancellationToken);
    }
}
