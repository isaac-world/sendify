using NSubstitute;

using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Registration;
using Sendify.Application.Telegram;
using Sendify.Application.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Exceptions;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Tests;

public class RequestRegistrationOtpHandlerTests
{
    [Fact]
    public async Task Handle_WhenRateLimitIsReached_DoesNotSendOtp()
    {
        var challenges = Substitute.For<IOtpChallengeRepository>();
        var sender = Substitute.For<IOtpSender>();
        challenges.CountCreatedSinceAsync(Arg.Any<PhoneNumber>(), Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(OtpPolicy.MaxSendsPerWindow));
        var handler = new RequestRegistrationOtpHandler(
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
            new InMemoryOtpChallengeRepository(database),
            new RecordingOtpSender(),
            database,
            clock,
            new ErrorText(),
            new OtpIssuer());

        var result = await handler.Handle(new RequestRegistrationOtpCommand(phone.Value), CancellationToken.None);

        result.Errors.Single().Code.Should().Be(ErrorCodes.OtpRateLimited);
    }

    [Fact]
    public async Task Handle_WhenPhoneIsAlreadyRegistered_StillSendsACode()
    {
        var database = new InMemoryDatabase();
        var clock = new FakeClock();
        var sender = new RecordingOtpSender();
        var phone = PhoneNumber.Parse("+994501234567").Value;
        database.Users.Add(User.Register(phone, DateTimeOffset.UnixEpoch).Value);
        var handler = new RequestRegistrationOtpHandler(
            new InMemoryOtpChallengeRepository(database),
            sender,
            database,
            clock,
            new ErrorText(),
            new OtpIssuer());

        var result = await handler.Handle(new RequestRegistrationOtpCommand(phone.Value), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.ExpiresAt.Should().Be(clock.UtcNow.Add(OtpPolicy.Lifetime));
        sender.Sent.Should().ContainSingle();
        sender.Sent[0].Phone.Should().Be(phone.Value);
        sender.Sent[0].Code.Should().HaveLength(OtpPolicy.CodeLength);
    }
}

public class VerifyRegistrationOtpHandlerTests
{
    [Fact]
    public async Task Handle_WhenThePhoneIsRegisteredAndNoCodeWasSent_ReturnsOtpNotFound()
    {
        var database = new InMemoryDatabase();
        var phone = PhoneNumber.Parse("+994501234567").Value;
        database.Users.Add(User.Register(phone, DateTimeOffset.UnixEpoch).Value);
        var handler = CreateHandler(database);

        var result = await handler.Handle(new VerifyRegistrationOtpCommand(phone.Value, "123456"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().ContainSingle().Which.Code.Should().Be(ErrorCodes.OtpNotFound);
        database.Users.Should().ContainSingle();
        database.RefreshTokens.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WhenInsertRacesAnExistingUser_SignsInThatUser()
    {
        var database = new InMemoryDatabase();
        var clock = new FakeClock();
        var phone = PhoneNumber.Parse("+994501234567").Value;
        database.OtpChallenges.Add(OtpChallenge.Issue(phone, "123456", clock.UtcNow));
        var handler = new VerifyRegistrationOtpHandler(
            new InsertRaceUserRepository(database),
            new InMemoryOtpChallengeRepository(database),
            new InMemoryRefreshTokenRepository(database),
            new TestAccessTokenIssuer(),
            database,
            clock,
            new ErrorText(),
            new TelegramInitDataVerifier(
                clock,
                new TelegramAuthSettings(TelegramInitDataFactory.BotToken, TelegramAuthSettings.DefaultInitDataMaxAge),
                new ErrorText()));

        var result = await handler.Handle(new VerifyRegistrationOtpCommand(phone.Value, "123456"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        database.Users.Should().ContainSingle();
        result.Value.UserId.Should().Be(database.Users[0].Id);
        result.Value.PhoneLast4.Should().Be("4567");
        result.Value.AccessToken.Should().NotContain(phone.Value);
        result.Value.RefreshToken.Should().NotContain(phone.Value);
        database.RefreshTokens.Should().ContainSingle(token => token.UserId == database.Users[0].Id);
    }

    private static VerifyRegistrationOtpHandler CreateHandler(InMemoryDatabase database) =>
        new(
            new InMemoryUserRepository(database),
            new InMemoryOtpChallengeRepository(database),
            new InMemoryRefreshTokenRepository(database),
            new TestAccessTokenIssuer(),
            database,
            new FakeClock(),
            new ErrorText(),
            new TelegramInitDataVerifier(
                new FakeClock(),
                new TelegramAuthSettings(TelegramInitDataFactory.BotToken, TelegramAuthSettings.DefaultInitDataMaxAge),
                new ErrorText()));

    /// <summary>
    /// The first insert loses to a user that is already stored, which is the concurrent-registration race.
    /// </summary>
    private sealed class InsertRaceUserRepository(InMemoryDatabase database) : IUserRepository
    {
        private readonly InMemoryUserRepository _inner = new(database);

        public Task<User?> FindByPhoneAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken) =>
            _inner.FindByPhoneAsync(phoneNumber, cancellationToken);

        public Task<User?> FindByTelegramUserIdAsync(long telegramUserId, CancellationToken cancellationToken) =>
            _inner.FindByTelegramUserIdAsync(telegramUserId, cancellationToken);

        public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
            _inner.GetByIdAsync(id, cancellationToken);

        public Task AddAsync(User user, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var winner = User.Register(user.PhoneNumber, user.CreatedAt).Value;
            database.Users.Add(winner);
            throw new DuplicatePhoneException();
        }
    }
}
