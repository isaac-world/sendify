using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public sealed record CountryCode
{
    private CountryCode(string value) => Value = value;

    public string Value { get; }

    public static Result<CountryCode> Create(string? input, string requiredCode, string invalidCode)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result<CountryCode>.Fail(requiredCode);
        }

        var trimmed = input.Trim();
        if (trimmed.Length != FieldLimits.CountryCodeLength || trimmed.Any(character => !char.IsAsciiLetter(character)))
        {
            return Result<CountryCode>.Fail(invalidCode);
        }

        return Result<CountryCode>.Ok(new CountryCode(trimmed.ToUpperInvariant()));
    }

    public static CountryCode FromPersisted(string value) => new(value);
}
