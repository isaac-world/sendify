using System.Reflection;

using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class ContactEventTests
{
    [Fact]
    public void Record_WhenIdsArePresent_IsImmutableAndKeepsTheChannel()
    {
        var senderId = Guid.CreateVersion7();
        var travelerId = Guid.CreateVersion7();
        var tripId = Guid.CreateVersion7();
        var requestId = Guid.CreateVersion7();
        var occurredAt = new DateTimeOffset(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);

        var contactEvent = ContactEvent.Record(
            senderId,
            travelerId,
            tripId,
            requestId,
            ContactChannel.WhatsApp,
            occurredAt).Value;

        contactEvent.SenderId.Should().Be(senderId);
        contactEvent.TravelerId.Should().Be(travelerId);
        contactEvent.TripId.Should().Be(tripId);
        contactEvent.SendRequestId.Should().Be(requestId);
        contactEvent.Channel.Should().Be(ContactChannel.WhatsApp);
        contactEvent.OccurredAt.Should().Be(occurredAt);
        contactEvent.GetType().GetProperties().Should().OnlyContain(property => property.SetMethod == null || !property.SetMethod.IsPublic);
    }

    [Fact]
    public void Record_WhenIdsAreEmpty_ReturnsEveryRequiredCode()
    {
        var result = ContactEvent.Record(Guid.Empty, Guid.Empty, Guid.Empty, Guid.Empty, ContactChannel.Sms, DateTimeOffset.UnixEpoch);

        result.Errors.Select(error => error.Code).Should().BeEquivalentTo(
        [
            ErrorCodes.ContactSenderRequired,
            ErrorCodes.ContactTravelerRequired,
            ErrorCodes.ContactTripRequired,
            ErrorCodes.ContactSendRequestRequired,
        ]);
    }
}

public class ContactLinkTests
{
    private static readonly PhoneNumber Phone = PhoneNumber.Parse("+994501234567").Value;

    [Theory]
    [InlineData(ContactChannel.Sms, "sms:+994501234567")]
    [InlineData(ContactChannel.Call, "tel:+994501234567")]
    [InlineData(ContactChannel.WhatsApp, "https://wa.me/994501234567")]
    [InlineData(ContactChannel.Telegram, "https://t.me/+994501234567")]
    public void Build_WhenChannelUsesThePhone_ReturnsTheDeeplink(ContactChannel channel, string expected)
    {
        ContactLinks.Build(channel, Phone, null).Value.Should().Be(expected);
    }

    [Fact]
    public void Build_WhenEmailIsPresent_ReturnsMailto()
    {
        var email = EmailAddress.Create("traveler@example.com").Value;

        ContactLinks.Build(ContactChannel.Email, Phone, email).Value.Should().Be("mailto:traveler@example.com");
    }

    [Fact]
    public void Build_WhenEmailIsMissing_ReturnsEmailMissing()
    {
        ContactLinks.Build(ContactChannel.Email, Phone, null).Errors.Single().Code.Should().Be(ErrorCodes.ContactEmailMissing);
    }

    [Fact]
    public void Create_WhenEmailIsMalformed_ReturnsInvalid()
    {
        EmailAddress.Create("not-an-email").Errors.Single().Code.Should().Be(ErrorCodes.EmailInvalid);
    }
}

public class UserTests
{
    [Fact]
    public void Register_WhenPhoneIsValid_StoresE164AndLast4()
    {
        var phone = PhoneNumber.Parse("+994501234567").Value;
        var createdAt = new DateTimeOffset(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);

        var user = User.Register(phone, createdAt, "  Nigar  ").Value;

        user.Id.Should().NotBe(Guid.Empty);
        user.PhoneNumber.Should().Be(phone);
        user.PhoneLast4.Should().Be("4567");
        user.DisplayName.Should().Be("Nigar");
        user.CreatedAt.Should().Be(createdAt);
        user.Locale.Should().Be(Locales.English);
        user.TimeZone.Should().Be(TimeZones.AsiaBaku);
    }

    [Fact]
    public void Register_WhenDisplayNameIsTooLong_ReturnsInvalid()
    {
        var phone = PhoneNumber.Parse("+994501234567").Value;

        var result = User.Register(phone, DateTimeOffset.UnixEpoch, new string('a', FieldLimits.DisplayNameMaxLength + 1));

        result.Errors.Single().Code.Should().Be(ErrorCodes.UserDisplayNameInvalid);
    }

    [Fact]
    public void SetEmail_WhenAddressIsValid_StoresIt()
    {
        var user = User.Register(PhoneNumber.Parse("+994501234567").Value, DateTimeOffset.UnixEpoch).Value;

        user.SetEmail("traveler@example.com").IsSuccess.Should().BeTrue();

        user.Email!.Value.Should().Be("traveler@example.com");
    }

    [Fact]
    public void LinkTelegram_WhenIdIsNew_StoresIt()
    {
        var user = User.Register(PhoneNumber.Parse("+994501234567").Value, DateTimeOffset.UnixEpoch).Value;

        user.LinkTelegram(279058397).IsSuccess.Should().BeTrue();

        user.TelegramUserId.Should().Be(279058397);
        user.LinkTelegram(279058397).IsSuccess.Should().BeTrue();
    }

    [Fact]
    public void LinkTelegram_WhenADifferentIdIsAlreadyStored_ReturnsConflict()
    {
        var user = User.Register(PhoneNumber.Parse("+994501234567").Value, DateTimeOffset.UnixEpoch).Value;
        user.LinkTelegram(1).IsSuccess.Should().BeTrue();

        var result = user.LinkTelegram(2);

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramUserAlreadyLinked);
        user.TelegramUserId.Should().Be(1);
    }
}

public class RefreshTokenTests
{
    [Fact]
    public void Issue_WhenHashIsPresent_ExpiresAfterThirtyDays()
    {
        var now = new DateTimeOffset(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);
        var raw = RefreshToken.GenerateRawToken();
        var token = RefreshToken.Issue(Guid.CreateVersion7(), RefreshToken.Hash(raw), now);

        token.TokenHash.Should().NotBe(raw);
        token.TokenHash.Should().HaveLength(64);
        token.ExpiresAt.Should().Be(now.Add(AuthPolicy.RefreshTokenLifetime));
        token.IsActive(now).Should().BeTrue();
        token.IsActive(token.ExpiresAt).Should().BeFalse();
    }

    [Fact]
    public void Revoke_WhenCalledTwice_Throws()
    {
        var token = RefreshToken.Issue(Guid.CreateVersion7(), RefreshToken.Hash("raw-token"), DateTimeOffset.UnixEpoch);
        var replacement = Guid.CreateVersion7();

        token.Revoke(DateTimeOffset.UnixEpoch, replacement);

        token.RevokedAt.Should().Be(DateTimeOffset.UnixEpoch);
        token.ReplacedByTokenId.Should().Be(replacement);
        token.IsActive(DateTimeOffset.UnixEpoch).Should().BeFalse();
        var act = () => token.Revoke(DateTimeOffset.UnixEpoch, null);
        act.Should().Throw<InvalidOperationException>().WithMessage(ErrorCodes.RefreshTokenAlreadyRevoked);
    }
}

public class ArchitectureTests
{
    [Fact]
    public void DomainAssembly_DoesNotReferenceEntityFramework()
    {
        typeof(User).Assembly.GetReferencedAssemblies()
            .Select(assembly => assembly.Name)
            .Should()
            .NotContain(name => name != null && name.Contains("EntityFramework", StringComparison.Ordinal));
    }

    [Fact]
    public void DomainEntities_DoNotExposeEfAttributes()
    {
        var domain = typeof(User).Assembly;
        domain.GetTypes()
            .SelectMany(type => type.GetCustomAttributes(inherit: true))
            .Concat(domain.GetTypes().SelectMany(type => type.GetProperties()).SelectMany(property => property.GetCustomAttributes()))
            .Select(attribute => attribute.GetType().Namespace)
            .Should()
            .NotContain(ns => ns != null && ns.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal));
    }
}
