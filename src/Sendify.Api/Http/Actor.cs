using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;

namespace Sendify.Api.Http;

internal static class Actor
{
    public static IResult? Require(ClaimsPrincipal user, IErrorText text, out Guid userId)
    {
        var value = user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(value, out userId) || userId == Guid.Empty)
        {
            userId = Guid.Empty;
            return ApiResults.Problem([ApplicationErrors.From(ErrorCodes.AuthRequired, text)]);
        }

        return null;
    }
}
