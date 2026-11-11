using NSubstitute;

using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Registration;
using Sendify.Application.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Tests;

public class RequestRegistrationOtpHandlerTests
{
    [Fact]
    public async Task Handle_WhenRateLimitIsReached_DoesNotSendOtp()
    {
        var users = Substitute.For<IUserRepository>();
        var challenges = Substitute.For<IOtpChallengeRepository>();
        var sender = Substitute.For<IOtpSender>();
        users.FindByPhoneAsync(Arg.Any<PhoneNumber>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<User?>(null));
        challenges.CountCreatedSinceAsync(Arg.Any<PhoneNumber>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(OtpPolicy.MaxSendsPerWindow));
        var handler = new RequestRegistrationOtpHandler(
            users,
            challenges,
            sender,
            Substitute.For<IUnitOfWork>(),
            new FakeClock(),
            new ErrorText(),
            new OtpIssuer());

        var result = await handler.Handle(new RequestRegistrationOtpCommand("+994501234567"), CancellationToken.None);

        result.Errors.Should().ContainSingle();
        result.Errors[0].Code.Should().Be(ErrorCodes.OtpRateLimited);
        result.Errors[0].StatusCode.Should().Be(HttpStatus.TooManyRequests);
        result.Errors[0].Message.Should().NotBe(ErrorCodes.OtpRateLimited);
        await sender.DidNotReceive().SendAsync(Arg.Any<PhoneNumber>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenEarlierSendsAreOutsideTheHour_IssuesAnotherCode()
    {
        var database = new InMemoryDatabase();
        var clock = new FakeClock();
        var sender = new RecordingOtpSender();
        var phone = PhoneNumber.Parse("+994501234567").Value;
        for (var index = 0; index < OtpPolicy.MaxSendsPerWindow; index++)
        {
            database.OtpChallenges.Add(OtpChallenge.Issue(phone, $"00000{index}", clock.UtcNow.Subtract(OtpPolicy.SendWindow)));
        }

        var handler = new RequestRegistrationOtpHandler(
            new InMemoryUserRepository(database),
            new InMemoryOtpChallengeRepository(database),
            sender,
            database,
            clock,
            new ErrorText(),
            new OtpIssuer());

        var result = await handler.Handle(new RequestRegistrationOtpCommand(phone.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        sender.Sent.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_WhenThreeSendsAreInsideTheHour_RejectsTheNext()
    {
        var database = new InMemoryDatabase();
        var clock = new FakeClock();
        var phone = PhoneNumber.Parse("+994501234567").Value;
        for (var index = 0; index < OtpPolicy.MaxSendsPerWindow; index++)
        {
            database.OtpChallenges.Add(OtpChallenge.Issue(phone, $"00000{index}", clock.UtcNow.Subtract(OtpPolicy.SendWindow).AddTicks(1)));
        }

        var handler = new RequestRegistrationOtpHandler(
            new InMemoryUserRepository(database),
            new InMemoryOtpChallengeRepository(database),
            new RecordingOtpSender(),
            database,
            clock,
            new ErrorText(),
            new OtpIssuer());

        var result = await handler.Handle(new RequestRegistrationOtpCommand(phone.Value), CancellationToken.None);

        result.Errors.Single().Code.Should().Be(ErrorCodes.OtpRateLimited);
    }
}
