using Sendify.Application.Registration;

namespace Sendify.Api.Http;

internal static class RefreshTokenCookie
{
    public const string Name = "sendify_refresh_token";

    public const string Path = "/api/v1/auth";

    public static void Set(HttpContext httpContext, RegistrationSession session) =>
        httpContext.Response.Cookies.Append(
            Name,
            session.RefreshToken,
            Options(httpContext, session.RefreshTokenExpiresAt));

    public static void Clear(HttpContext httpContext) =>
        httpContext.Response.Cookies.Delete(Name, Options(httpContext, expires: null));

    public static string? Read(HttpContext httpContext) =>
        httpContext.Request.Cookies.TryGetValue(Name, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;

    private static CookieOptions Options(HttpContext httpContext, DateTimeOffset? expires)
    {
        var environment = httpContext.RequestServices.GetRequiredService<IHostEnvironment>();
        return new CookieOptions
        {
            HttpOnly = true,
            SameSite = SameSiteMode.Lax,
            Path = Path,
            Secure = !environment.IsDevelopment() || httpContext.Request.IsHttps,
            Expires = expires,
            IsEssential = true,
        };
    }
}
