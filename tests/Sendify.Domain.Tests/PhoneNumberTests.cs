using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("+994501234567")]
    [InlineData("0501234567")]
    [InlineData("0511234567")]
    [InlineData("0551234567")]
    [InlineData("0601234567")]
    [InlineData("0701234567")]
    [InlineData("0771234567")]
    [InlineData("0991234567")]
    [InlineData("050 123 45 67")]
    public void Parse_WhenAzerbaijanMobile_ReturnsE164(string input)
    {
        var phone = PhoneNumber.Parse(input);

        phone.IsSuccess.Should().BeTrue();
        phone.Value.Value.Should().StartWith("+994");
        phone.Value.Value.Should().HaveLength(13);
    }

    [Fact]
    public void Parse_WhenInternationalFormat_KeepsCanonicalE164()
    {
        var phone = PhoneNumber.Parse("+994501234567").Value;

        phone.Value.Should().Be("+994501234567");
        phone.Last4.Should().Be("4567");
    }

    [Theory]
    [InlineData(null, ErrorCodes.PhoneRequired)]
    [InlineData("   ", ErrorCodes.PhoneRequired)]
    [InlineData("not-a-phone", ErrorCodes.PhoneInvalid)]
    [InlineData("123", ErrorCodes.PhoneInvalid)]
    [InlineData("+9945012345", ErrorCodes.PhoneInvalid)]
    public void Parse_WhenInputIsNotAPhone_ReturnsError(string? input, string code)
    {
        var phone = PhoneNumber.Parse(input);

        phone.IsFailure.Should().BeTrue();
        phone.Errors.Should().ContainSingle().Which.Code.Should().Be(code);
    }

    [Fact]
    public void FromPersisted_WhenStoredValueIsE164_RoundTrips()
    {
        PhoneNumber.FromPersisted("+994501234567").Value.Should().Be("+994501234567");
    }
}
