using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Persistence;

internal static class EnumListCodec
{
    public static string SerializeParcelTypes(List<ParcelType> values) =>
        string.Join(',', values.Select(value => value.ToString()));

    public static List<ParcelType> DeserializeParcelTypes(string value) =>
        string.IsNullOrEmpty(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ParcelType>).ToList();

    public static string SerializeChannels(List<ContactChannel> values) =>
        string.Join(',', values.Select(value => value.ToString()));

    public static List<ContactChannel> DeserializeChannels(string value) =>
        string.IsNullOrEmpty(value)
            ? []
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ContactChannel>).ToList();
}

internal sealed class PhoneNumberConverter : ValueConverter<PhoneNumber, string>
{
    public PhoneNumberConverter(ISecretProtector protector)
        : base(
            phone => protector.Encrypt(phone.Value, SecretPurpose.Phone),
            payload => PhoneNumber.FromPersisted(protector.Decrypt(payload, SecretPurpose.Phone)))
    {
    }
}

internal sealed class ProtectedStringConverter : ValueConverter<string, string>
{
    public ProtectedStringConverter(ISecretProtector protector, string purpose)
        : base(
            plain => protector.Encrypt(plain, purpose),
            payload => protector.Decrypt(payload, purpose))
    {
    }
}

internal sealed class EmailAddressConverter : ValueConverter<EmailAddress?, string?>
{
    public EmailAddressConverter()
        : base(
            email => email == null ? null : email.Value,
            value => value == null ? null : EmailAddress.FromPersisted(value))
    {
    }
}

internal sealed class CityNameConverter : ValueConverter<CityName, string>
{
    public CityNameConverter()
        : base(city => city.Value, value => CityName.FromPersisted(value))
    {
    }
}

internal sealed class CountryCodeConverter : ValueConverter<CountryCode, string>
{
    public CountryCodeConverter()
        : base(country => country.Value, value => CountryCode.FromPersisted(value))
    {
    }
}

internal sealed class WeightKgConverter : ValueConverter<WeightKg, decimal>
{
    public WeightKgConverter()
        : base(weight => weight.Value, value => WeightKg.FromPersisted(value))
    {
    }
}

internal sealed class TripStatusConverter : ValueConverter<TripStatus, string>
{
    public TripStatusConverter()
        : base(status => status.Value.ToString(), value => TripStatus.FromPersisted(value))
    {
    }
}

internal sealed class SendRequestStatusConverter : ValueConverter<SendRequestStatus, string>
{
    public SendRequestStatusConverter()
        : base(status => status.Value.ToString(), value => SendRequestStatus.FromPersisted(value))
    {
    }
}
