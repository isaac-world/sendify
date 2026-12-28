namespace Sendify.Shared;

public sealed record ApiProblem(string Type, string Title, int Status, IReadOnlyList<ApiError> Errors);

public sealed record ApiError(string Code, string Message);

public sealed record SendOtpRequest(string? PhoneNumber);

public sealed record SendOtpResponse(DateTimeOffset ExpiresAt);

public sealed record VerifyOtpRequest(string? PhoneNumber, string? Code, string? InitData = null);

public sealed record TelegramAuthRequest(string? InitData);

public sealed record TelegramAuthResponse(
    bool Linked,
    string? AccessToken,
    string? RefreshToken,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? RefreshTokenExpiresAt,
    Guid? UserId,
    string? PhoneLast4);

public sealed record RefreshSessionRequest(string? RefreshToken);

public sealed record TokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset ExpiresAt,
    DateTimeOffset RefreshTokenExpiresAt,
    Guid UserId,
    string PhoneLast4);

public sealed record PostTripBody(
    string? FromCity,
    string? FromCountry,
    string? ToCity,
    string? ToCountry,
    DateOnly? TravelDate,
    IReadOnlyList<string>? AcceptedParcelTypes,
    decimal? MaxWeightKg,
    decimal? PriceAmount,
    string? PriceCurrency,
    bool PriceNegotiable,
    IReadOnlyList<string>? ContactChannels,
    string? Notes,
    string? Email);

public sealed record ChangeTripStatusRequest(string? Status);

public sealed record TripResponse(
    Guid Id,
    Guid TravelerId,
    string FromCity,
    string FromCountry,
    string ToCity,
    string ToCountry,
    DateOnly TravelDate,
    IReadOnlyList<string> AcceptedParcelTypes,
    decimal MaxWeightKg,
    decimal? PriceAmount,
    string? PriceCurrency,
    bool PriceNegotiable,
    IReadOnlyList<string> ContactChannels,
    string? Notes,
    string Status,
    DateTimeOffset ExpiresAt,
    string TravelerPhoneLast4);

public sealed record PostSendRequestBody(
    string? FromCity,
    string? FromCountry,
    string? ToCity,
    string? ToCountry,
    DateOnly? Deadline,
    string? ParcelType,
    decimal? WeightKg,
    decimal? LengthCm,
    decimal? WidthCm,
    decimal? HeightCm,
    string? Notes);

public sealed record ChangeSendRequestStatusRequest(string? Status);

public sealed record SendRequestResponse(
    Guid Id,
    Guid SenderId,
    string FromCity,
    string FromCountry,
    string ToCity,
    string ToCountry,
    DateOnly Deadline,
    string ParcelType,
    decimal WeightKg,
    decimal? LengthCm,
    decimal? WidthCm,
    decimal? HeightCm,
    string? Notes,
    string Status);

public sealed record CreateContactEventRequest(Guid? TripId, Guid? SendRequestId, string? Channel);

public sealed record ContactEventResponse(Guid Id, string Channel, string Deeplink);
