using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Contact;

/// <summary>
/// Builds a contact deeplink from a channel and the traveler's stored phone or email.
/// Telegram uses the phone link (<c>https://t.me/+</c> and the digits) because a Telegram username is not stored.
/// </summary>
public static class ContactChannelDeeplinkService
{
    /// <summary>
    /// Returns the deeplink for <paramref name="channel"/>.
    /// </summary>
    /// <param name="channel">The channel the traveler offers.</param>
    /// <param name="phone">The traveler's E.164 phone number.</param>
    /// <param name="email">The traveler's email. Required for the Email channel.</param>
    /// <returns>The deeplink, or <c>contact.email_missing</c> when Email has no address.</returns>
    public static Result<string> Build(ContactChannel channel, PhoneNumber phone, EmailAddress? email) =>
        ContactLinks.Build(channel, phone, email);
}
