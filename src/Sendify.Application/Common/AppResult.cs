using Sendify.Application.Localization;
using Sendify.Domain.Common;

namespace Sendify.Application.Common;

public sealed record ApplicationError(string Code, string Message, int StatusCode);

public static class HttpStatus
{
    public const int BadRequest = 400;
    public const int Unauthorized = 401;
    public const int Forbidden = 403;
    public const int NotFound = 404;
    public const int Conflict = 409;
    public const int UnprocessableEntity = 422;
    public const int TooManyRequests = 429;
    public const int InternalServerError = 500;
    public const int ServiceUnavailable = 503;

    public static int For(string code) => code switch
    {
        ErrorCodes.ContactForbidden
            or ErrorCodes.TripNotOwner
            or ErrorCodes.SendRequestNotOpen
            or ErrorCodes.SendRequestNotOwner => Forbidden,
        ErrorCodes.ContactTripUnavailable
            or ErrorCodes.TripInvalidStatusTransition
            or ErrorCodes.SendRequestInvalidStatusTransition
            or ErrorCodes.TripStatusChangeInvalid => UnprocessableEntity,
        ErrorCodes.TripNotFound
            or ErrorCodes.SendRequestNotFound
            or ErrorCodes.TripTravelerNotFound
            or ErrorCodes.SendRequestSenderNotFound => NotFound,
        ErrorCodes.UserPhoneAlreadyRegistered
            or ErrorCodes.TelegramAlreadyLinked
            or ErrorCodes.TelegramUserAlreadyLinked => Conflict,
        ErrorCodes.OtpRateLimited or ErrorCodes.OtpLocked => TooManyRequests,
        ErrorCodes.OtpIncorrect
            or ErrorCodes.OtpExpired
            or ErrorCodes.OtpAlreadyUsed
            or ErrorCodes.OtpNotFound
            or ErrorCodes.RefreshTokenInvalid
            or ErrorCodes.RefreshTokenExpired
            or ErrorCodes.RefreshTokenReused
            or ErrorCodes.AuthRequired
            or ErrorCodes.TelegramInitDataInvalid
            or ErrorCodes.TelegramInitDataExpired => Unauthorized,
        ErrorCodes.OtpDeliveryUnavailable
            or ErrorCodes.ApiNotConfigured
            or ErrorCodes.TelegramNotConfigured => ServiceUnavailable,
        ErrorCodes.Unexpected => InternalServerError,
        _ => BadRequest,
    };
}

public sealed class AppResult<T>
{
    private readonly T? _value;

    private AppResult(bool isSuccess, T? value, IReadOnlyList<ApplicationError> errors)
    {
        IsSuccess = isSuccess;
        _value = value;
        Errors = errors;
    }

    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException("result.has_no_value");

    public IReadOnlyList<ApplicationError> Errors { get; }

    public static AppResult<T> Ok(T value) => new(true, value, []);

    public static AppResult<T> Fail(params ApplicationError[] errors) => new(false, default, errors);

    public static AppResult<T> Fail(IEnumerable<ApplicationError> errors) => new(false, default, errors.ToArray());
}

public static class ApplicationErrors
{
    public static ApplicationError From(string code, IErrorText text) =>
        new(code, text.For(code), HttpStatus.For(code));

    public static AppResult<T> FromDomain<T>(Result<T> result, IErrorText text)
    {
        if (result.IsSuccess)
        {
            return AppResult<T>.Ok(result.Value);
        }

        return AppResult<T>.Fail(result.Errors.Select(error => From(error.Code, text)));
    }

    public static AppResult<T> Fail<T>(string code, IErrorText text) =>
        AppResult<T>.Fail(From(code, text));
}
