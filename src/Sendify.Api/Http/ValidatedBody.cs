using FluentValidation;

using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;

namespace Sendify.Api.Http;

internal sealed class ValidatedBody<TRequest> : IEndpointFilter
    where TRequest : class
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var text = context.HttpContext.RequestServices.GetRequiredService<IErrorText>();
        var request = context.Arguments.OfType<TRequest>().FirstOrDefault();
        if (request is null)
        {
            return ApiResults.Problem([ApplicationErrors.From(ErrorCodes.RequestInvalid, text)]);
        }

        var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
        var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);
        if (!result.IsValid)
        {
            var errors = result.Errors
                .Select(failure => new ApplicationError(
                    string.IsNullOrWhiteSpace(failure.ErrorCode) ? ErrorCodes.RequestInvalid : failure.ErrorCode,
                    failure.ErrorMessage,
                    HttpStatus.BadRequest))
                .ToArray();
            return ApiResults.Problem(errors);
        }

        return await next(context);
    }
}
