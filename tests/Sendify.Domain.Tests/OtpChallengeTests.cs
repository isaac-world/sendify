using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Tests;

public class OtpChallengeTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);
    private static readonly PhoneNumber Phone = PhoneNumber.Parse("+994501234567").Value;

    [Theory]
    [InlineData(0, "000000")]
    [InlineData(42, "000042")]
    [InlineData(999999, "999999")]
    public void Format_WhenValueIsInRange_PadsToSixDigits(int value, string expected)
    {
        OtpIssuer.Format(value).Should().Be(expected);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1_000_000)]
    public void Format_WhenValueIsOutOfRange_Throws(int value)
    {
        var act = () => OtpIssuer.Format(value);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Issue_WhenCalled_CreatesSixDigitCodeExpiringInFiveMinutes()
    {
        var issued = new OtpIssuer().Issue(Phone, Now);

        issued.Code.Should().MatchRegex("^[0-9]{6}$");
        issued.Challenge.ExpiresAt.Should().Be(Now.Add(OtpPolicy.Lifetime));
        issued.Challenge.Verify(issued.Code, Now).Should().Be(OtpVerifyStatus.Success);
    }

    [Fact]
    public void Verify_WhenCodeIsWrong_IncrementsAttemptsAndLocksOnTheThird()
    {
        var challenge = OtpChallenge.Issue(Phone, "123456", Now);

        challenge.Verify("000000", Now).Should().Be(OtpVerifyStatus.Incorrect);
        challenge.Verify("000001", Now).Should().Be(OtpVerifyStatus.Incorrect);
        challenge.Verify("000002", Now).Should().Be(OtpVerifyStatus.Locked);
        challenge.AttemptCount.Should().Be(OtpPolicy.MaxAttempts);
        challenge.Verify("123456", Now.AddMinutes(1)).Should().Be(OtpVerifyStatus.Locked);
    }

    [Fact]
    public void Verify_WhenNowEqualsExpiry_ReturnsExpiredWithoutConsuming()
    {
        var challenge = OtpChallenge.Issue(Phone, "123456", Now);

        challenge.Verify("123456", challenge.ExpiresAt).Should().Be(OtpVerifyStatus.Expired);
        challenge.Verify("123456", challenge.ExpiresAt.AddTicks(-1)).Should().Be(OtpVerifyStatus.Success);
    }

    [Fact]
    public void Verify_WhenAlreadyUsed_ReturnsAlreadyUsed()
    {
        var challenge = OtpChallenge.Issue(Phone, "123456", Now);
        challenge.Verify("123456", Now);

        challenge.Verify("123456", Now).Should().Be(OtpVerifyStatus.AlreadyUsed);
    }

    [Theory]
    [InlineData("123456", "123456", true)]
    [InlineData("123456", "123457", false)]
    [InlineData("123456", "12345", false)]
    [InlineData("", "", true)]
    public void SecureCompare_Equals_WhenLengthsMayDiffer_ComparesFullValues(string left, string right, bool expected)
    {
        SecureCompare.Equals(left, right).Should().Be(expected);
    }
}
