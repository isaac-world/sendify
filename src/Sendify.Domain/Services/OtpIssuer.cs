using System.Globalization;
using System.Security.Cryptography;

using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Services;

public sealed record IssuedOtp(OtpChallenge Challenge, string Code);

public sealed class OtpIssuer
{
    public IssuedOtp Issue(PhoneNumber phoneNumber, DateTimeOffset now)
    {
        var code = Format(RandomNumberGenerator.GetInt32(0, 1_000_000));
        return new IssuedOtp(OtpChallenge.Issue(phoneNumber, code, now), code);
    }

    public static string Format(int value)
    {
        if (value is < 0 or > 999_999)
        {
            throw new ArgumentOutOfRangeException(nameof(value), ErrorCodes.OtpCodeInvalid);
        }

        return value.ToString("D6", CultureInfo.InvariantCulture);
    }
}
