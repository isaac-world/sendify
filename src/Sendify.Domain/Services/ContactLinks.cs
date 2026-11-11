using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Services;

public static class ContactLinks
{
    public const string Sms = "sms:";
    public const string Call = "tel:";
    public const string WhatsApp = "https://wa.me/";
    public const string Telegram = "https://t.me/+";
    public const string Email = "mailto:";

    public static Result<string> Build(ContactChannel channel, PhoneNumber phone, EmailAddress? email)
    {
        var digits = phone.Value.StartsWith('+') ? phone.Value[1..] : phone.Value;
        return channel switch
        {
            ContactChannel.Sms => Result<string>.Ok(Sms + phone.Value),
            ContactChannel.Call => Result<string>.Ok(Call + phone.Value),
            ContactChannel.WhatsApp => Result<string>.Ok(WhatsApp + digits),
            ContactChannel.Telegram => Result<string>.Ok(Telegram + digits),
            ContactChannel.Email when email is not null => Result<string>.Ok(Email + email.Value),
            ContactChannel.Email => Result<string>.Fail(ErrorCodes.ContactEmailMissing),
            _ => Result<string>.Fail(ErrorCodes.ContactChannelInvalid),
        };
    }
}
