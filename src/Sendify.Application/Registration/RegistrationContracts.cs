namespace Sendify.Application.Registration;

public sealed record RequestRegistrationOtpCommand(string? PhoneNumber);

public sealed record VerifyRegistrationOtpCommand(string? PhoneNumber, string? Code, string? InitData = null);

public sealed record OtpRequestReceipt(Guid ChallengeId, DateTimeOffset ExpiresAt);

public sealed record RegistrationSession(
    Guid UserId,
    string PhoneLast4,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
