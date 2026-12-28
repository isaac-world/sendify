using Sendify.Application.Registration;
using Sendify.Application.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Tests;

public class TelegramSessionHandlerTests
{
    [Fact]
    public async Task Handle_WhenTelegramUserIsLinked_IssuesASession()
    {
        var harness = new AppHarness();
        var user = await harness.AddUserAsync("+994501234567");
        user.LinkTelegram(99).IsSuccess.Should().BeTrue();
        var initData = TelegramInitDataFactory.Create(99, harness.Clock.UtcNow);

        var result = await harness.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Linked.Should().BeTrue();
        result.Value.Session.Should().NotBeNull();
        result.Value.Session!.UserId.Should().Be(user.Id);
        result.Value.Session.PhoneLast4.Should().Be("4567");
        harness.Database.RefreshTokens.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_WhenTelegramUserIsNotLinked_ReturnsUnlinkedWithoutASession()
    {
        var harness = new AppHarness();
        var initData = TelegramInitDataFactory.Create(99, harness.Clock.UtcNow);

        var result = await harness.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Linked.Should().BeFalse();
        result.Value.Session.Should().BeNull();
        harness.Database.RefreshTokens.Should().BeEmpty();
        harness.Database.Users.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenInitDataIsTampered_DoesNotIssueASession()
    {
        var harness = new AppHarness();
        var initData = TelegramInitDataFactory.Create(99, harness.Clock.UtcNow, hashOverride: new string('b', 64));

        var result = await harness.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramInitDataInvalid);
        harness.Database.RefreshTokens.Should().BeEmpty();
    }

    [Fact]
    public async Task VerifyOtp_WhenInitDataIsPresent_LinksTheTelegramUser()
    {
        var harness = new AppHarness();
        harness.Phone = "+994501234567";
        (await harness.RequestOtp.Handle(new RequestRegistrationOtpCommand(harness.Phone), CancellationToken.None))
            .IsSuccess.Should().BeTrue();
        var initData = TelegramInitDataFactory.Create(77, harness.Clock.UtcNow);

        var result = await harness.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand(harness.Phone, harness.OtpSender.LastCode, initData),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        harness.Database.Users.Should().ContainSingle().Which.TelegramUserId.Should().Be(77);

        var bridged = await harness.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);
        bridged.Value.Linked.Should().BeTrue();
        bridged.Value.Session!.UserId.Should().Be(result.Value.UserId);
    }

    [Fact]
    public async Task VerifyOtp_WhenTelegramUserBelongsToAnotherAccount_ReturnsConflict()
    {
        var harness = new AppHarness();
        var owner = User.Register(PhoneNumber.Parse("+994501111111").Value, harness.Clock.UtcNow).Value;
        owner.LinkTelegram(77).IsSuccess.Should().BeTrue();
        harness.Database.Users.Add(owner);
        harness.Phone = "+994501234567";
        (await harness.RequestOtp.Handle(new RequestRegistrationOtpCommand(harness.Phone), CancellationToken.None))
            .IsSuccess.Should().BeTrue();
        var initData = TelegramInitDataFactory.Create(77, harness.Clock.UtcNow);

        var result = await harness.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand(harness.Phone, harness.OtpSender.LastCode, initData),
            CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Single().Code.Should().Be(ErrorCodes.TelegramAlreadyLinked);
        result.Errors.Single().StatusCode.Should().Be(409);
    }
}
