using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Entities;

public sealed class OtpChallenge
{
    private OtpChallenge()
    {
        PhoneNumber = null!;
        Code = string.Empty;
    }

    private OtpChallenge(Guid id, PhoneNumber phoneNumber, string code, DateTimeOffset createdAt)
    {
        Id = id;
        PhoneNumber = phoneNumber;
        Code = code;
        CreatedAt = createdAt;
        ExpiresAt = createdAt.Add(OtpPolicy.Lifetime);
    }

    public Guid Id { get; private set; }

    public PhoneNumber PhoneNumber { get; private set; }

    private string Code { get; set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public int AttemptCount { get; private set; }

    public bool IsConsumed { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static OtpChallenge Issue(PhoneNumber phoneNumber, string code, DateTimeOffset now) =>
        new(Guid.CreateVersion7(), phoneNumber, code, now);

    public OtpVerifyStatus Verify(string? providedCode, DateTimeOffset now)
    {
        var matches = SecureCompare.Equals(Code, providedCode ?? string.Empty);
        if (IsConsumed)
        {
            return OtpVerifyStatus.AlreadyUsed;
        }

        if (now >= ExpiresAt)
        {
            return OtpVerifyStatus.Expired;
        }

        if (AttemptCount >= OtpPolicy.MaxAttempts)
        {
            return OtpVerifyStatus.Locked;
        }

        if (!matches)
        {
            AttemptCount++;
            return AttemptCount >= OtpPolicy.MaxAttempts
                ? OtpVerifyStatus.Locked
                : OtpVerifyStatus.Incorrect;
        }

        IsConsumed = true;
        return OtpVerifyStatus.Success;
    }
}
