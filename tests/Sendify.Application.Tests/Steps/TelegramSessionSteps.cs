using Reqnroll;

using Sendify.Application.Registration;
using Sendify.Application.Tests.Support;
using Sendify.Domain.Common;

namespace Sendify.Application.Tests.Steps;

[Binding]
public sealed class TelegramSessionSteps(AppHarness world)
{
    [Given("that user is linked to Telegram user {long}")]
    public void GivenUserLinked(long telegramUserId)
    {
        var user = world.Database.Users.Single();
        user.LinkTelegram(telegramUserId).IsSuccess.Should().BeTrue();
    }

    [When("the Mini App presents verified initData for Telegram user {long}")]
    public async Task WhenVerifiedInitData(long telegramUserId)
    {
        var initData = TelegramInitDataFactory.Create(telegramUserId, world.Clock.UtcNow);
        world.Results.Telegram = await world.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);
    }

    [When("the Mini App presents tampered initData for Telegram user {long}")]
    public async Task WhenTamperedInitData(long telegramUserId)
    {
        var initData = TelegramInitDataFactory.Create(telegramUserId, world.Clock.UtcNow, hashOverride: new string('c', 64));
        world.Results.Telegram = await world.TelegramSession.Handle(new TelegramSessionCommand(initData), CancellationToken.None);
    }

    [When("the sender submits the issued OTP code with verified initData for Telegram user {long}")]
    public async Task WhenSubmitIssuedWithTelegram(long telegramUserId)
    {
        var initData = TelegramInitDataFactory.Create(telegramUserId, world.Clock.UtcNow);
        world.Results.Registration = await world.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand(world.Phone, world.OtpSender.LastCode, initData),
            CancellationToken.None);
    }

    [Then("a Sendify session is issued for that user")]
    public void ThenSessionIssued()
    {
        world.Results.Telegram!.IsSuccess.Should().BeTrue();
        world.Results.Telegram.Value.Linked.Should().BeTrue();
        world.Results.Telegram.Value.Session!.UserId.Should().Be(world.Database.Users.Single().Id);
    }

    [Then("the Telegram session is unlinked")]
    public void ThenUnlinked()
    {
        world.Results.Telegram!.IsSuccess.Should().BeTrue();
        world.Results.Telegram.Value.Linked.Should().BeFalse();
        world.Results.Telegram.Value.Session.Should().BeNull();
    }

    [Then("the Telegram request is rejected with code {string}")]
    public void ThenTelegramRejected(string code)
    {
        world.Results.Telegram!.IsSuccess.Should().BeFalse();
        world.Results.Telegram.Errors.Should().ContainSingle().Which.Code.Should().Be(code);
    }

    [Then("that user is linked to Telegram user {long}")]
    public void ThenUserLinked(long telegramUserId)
    {
        world.Database.Users.Should().ContainSingle().Which.TelegramUserId.Should().Be(telegramUserId);
    }
}
