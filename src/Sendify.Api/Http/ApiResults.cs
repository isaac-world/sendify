using System.Net.Mime;

using Sendify.Application.Common;
using Sendify.Shared;

namespace Sendify.Api.Http;

internal static class ApiResults
{
    public static IResult Problem(IReadOnlyList<ApplicationError> errors)
    {
        var status = errors[0].StatusCode;
        var body = new ApiProblem(
            errors[0].Code,
            errors[0].Message,
            status,
            errors.Select(error => new ApiError(error.Code, error.Message)).ToArray());
        return Results.Json(body, statusCode: status, contentType: MediaTypeNames.Application.ProblemJson);
    }
}
