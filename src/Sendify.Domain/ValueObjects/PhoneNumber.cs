using PhoneNumbers;

using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public sealed record PhoneNumber
{
    public const string DefaultRegion = "AZ";

    private PhoneNumber(string value) => Value = value;

    public string Value { get; }

    public string Last4 => Value.Length >= 4 ? Value[^4..] : Value;

    public static Result<PhoneNumber> Parse(string? input, string defaultRegion = DefaultRegion)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result<PhoneNumber>.Fail(ErrorCodes.PhoneRequired);
        }

        var util = PhoneNumberUtil.GetInstance();
        PhoneNumbers.PhoneNumber parsed;
        try
        {
            parsed = util.Parse(input.Trim(), defaultRegion);
        }
        catch (NumberParseException)
        {
            return Result<PhoneNumber>.Fail(ErrorCodes.PhoneInvalid);
        }

        if (!util.IsValidNumber(parsed))
        {
            return Result<PhoneNumber>.Fail(ErrorCodes.PhoneInvalid);
        }

        var e164 = util.Format(parsed, PhoneNumberFormat.E164);
        return Result<PhoneNumber>.Ok(new PhoneNumber(e164));
    }

    public static PhoneNumber FromPersisted(string e164)
    {
        var parsed = Parse(e164, DefaultRegion);
        if (parsed.IsFailure)
        {
            throw new InvalidOperationException(ErrorCodes.PhoneInvalid);
        }

        return parsed.Value;
    }
}
