using System.Net.Mail;

using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public sealed record EmailAddress
{
    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public static Result<EmailAddress> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result<EmailAddress>.Fail(ErrorCodes.EmailInvalid);
        }

        var trimmed = input.Trim();
        if (trimmed.Length > FieldLimits.EmailMaxLength || !IsValid(trimmed))
        {
            return Result<EmailAddress>.Fail(ErrorCodes.EmailInvalid);
        }

        return Result<EmailAddress>.Ok(new EmailAddress(trimmed));
    }

    public static EmailAddress FromPersisted(string value) => new(value);

    private static bool IsValid(string value)
    {
        try
        {
            var address = new MailAddress(value);
            return string.Equals(address.Address, value, StringComparison.Ordinal)
                && address.Host.Contains('.', StringComparison.Ordinal);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
