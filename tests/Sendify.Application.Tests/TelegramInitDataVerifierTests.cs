using Sendify.Application.Localization;
using Sendify.Application.Telegram;
using Sendify.Application.Tests.Support;
using Sendify.Domain.Common;

namespace Sendify.Application.Tests;

public class TelegramInitDataVerifierTests
{
    [Fact]
    public void Verify_WhenSignatureAndAuthDateAreValid_ReturnsTheTelegramUserId()
    {
        var clock = new FakeClock();
        var verifier = CreateVerifier(clock);
        var initData = TelegramInitDataFactory.Create(279058397, clock.UtcNow);

        var result = verifier.Verify(initData);

        result.IsSuccess.Should().BeTrue();
        result.Value.TelegramUserId.Should().Be(279058397);
        result.Value.AuthDate.Should().Be(DateTimeOffset.FromUnixTimeSeconds(clock.UtcNow.ToUnixTimeSeconds()));
    }

    [Fact]
    public void Verify_WhenInitDataIsMissing_ReturnsRequired()
    {
        var result = CreateVerifier(new FakeClock()).Verify(" ");

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataRequired);
        result.Errors.Single().StatusCode.Should().Be(400);
    }

    [Fact]
    public void Verify_WhenHashIsMissing_ReturnsMalformed()
    {
        var result = CreateVerifier(new FakeClock()).Verify("auth_date=1&user=%7B%22id%22%3A1%7D");

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataMalformed);
        result.Errors.Single().StatusCode.Should().Be(400);
    }

    [Fact]
    public void Verify_WhenHashDoesNotMatch_ReturnsInvalid()
    {
        var clock = new FakeClock();
        var initData = TelegramInitDataFactory.Create(42, clock.UtcNow, hashOverride: new string('a', 64));

        var result = CreateVerifier(clock).Verify(initData);

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataInvalid);
        result.Errors.Single().StatusCode.Should().Be(401);
    }

    [Fact]
    public void Verify_WhenUserPayloadIsTampered_ReturnsInvalid()
    {
        var clock = new FakeClock();
        var initData = TelegramInitDataFactory.Create(42, clock.UtcNow);
        var tampered = initData.Replace(
            Uri.EscapeDataString("\"id\":42"),
            Uri.EscapeDataString("\"id\":43"),
            StringComparison.Ordinal);

        var result = CreateVerifier(clock).Verify(tampered);

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataInvalid);
    }

    [Fact]
    public void Verify_WhenAuthDateIsOutsideTheFreshnessWindow_ReturnsExpired()
    {
        var clock = new FakeClock();
        var initData = TelegramInitDataFactory.Create(42, clock.UtcNow.AddHours(-25));

        var result = CreateVerifier(clock).Verify(initData);

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataExpired);
        result.Errors.Single().StatusCode.Should().Be(401);
    }

    [Fact]
    public void Verify_WhenBotTokenIsMissing_ReturnsNotConfigured()
    {
        var clock = new FakeClock();
        var verifier = new TelegramInitDataVerifier(
            clock,
            new TelegramAuthSettings(null, TelegramAuthSettings.DefaultInitDataMaxAge),
            new ErrorText());

        var result = verifier.Verify(TelegramInitDataFactory.Create(42, clock.UtcNow));

        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramNotConfigured);
        result.Errors.Single().StatusCode.Should().Be(503);
    }

    private static TelegramInitDataVerifier CreateVerifier(FakeClock clock) =>
        new(
            clock,
            new TelegramAuthSettings(TelegramInitDataFactory.BotToken, TelegramAuthSettings.DefaultInitDataMaxAge),
            new ErrorText());
}
