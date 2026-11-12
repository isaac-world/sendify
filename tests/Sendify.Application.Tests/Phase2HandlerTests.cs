using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Application.Matching;
using Sendify.Application.Registration;
using Sendify.Application.SendRequests;
using Sendify.Application.Tests.Support;
using Sendify.Application.Trips;
using Sendify.Domain.Common;
using Sendify.Domain.Services;

namespace Sendify.Application.Tests;

public class Phase2HandlerTests
{
    [Fact]
    public async Task Rotate_WhenTokenWasAlreadyRotated_RevokesTheReplacement()
    {
        var world = new AppHarness();
        var text = new ErrorText();
        var issuer = new TestAccessTokenIssuer();
        await world.RequestOtp.Handle(new RequestRegistrationOtpCommand("+994501234567"), CancellationToken.None);
        var registered = await world.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand("+994501234567", world.OtpSender.LastCode),
            CancellationToken.None);
        var rotate = new RotateRefreshTokenHandler(world.Users, world.RefreshTokens, issuer, world.Database, world.Clock, text);

        var first = await rotate.Handle(new RefreshSessionCommand(registered.Value.RefreshToken), CancellationToken.None);
        var replay = await rotate.Handle(new RefreshSessionCommand(registered.Value.RefreshToken), CancellationToken.None);
        var replacement = await rotate.Handle(new RefreshSessionCommand(first.Value.RefreshToken), CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        first.Value.RefreshToken.Should().NotBe(registered.Value.RefreshToken);
        replay.IsSuccess.Should().BeFalse();
        replay.Errors.Single().Code.Should().Be(ErrorCodes.RefreshTokenReused);
        replacement.IsSuccess.Should().BeFalse();
        replacement.Errors.Single().Code.Should().Be(ErrorCodes.RefreshTokenInvalid);
        world.Database.RefreshTokens.Should().OnlyContain(token => token.RevokedAt != null);
    }

    [Fact]
    public async Task Logout_WhenCalled_MakesTheRefreshTokenInvalid()
    {
        var world = new AppHarness();
        var text = new ErrorText();
        await world.RequestOtp.Handle(new RequestRegistrationOtpCommand("+994551234567"), CancellationToken.None);
        var registered = await world.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand("+994551234567", world.OtpSender.LastCode),
            CancellationToken.None);
        var logout = new LogoutHandler(world.RefreshTokens, world.Database, world.Clock);
        var rotate = new RotateRefreshTokenHandler(
            world.Users,
            world.RefreshTokens,
            new TestAccessTokenIssuer(),
            world.Database,
            world.Clock,
            text);

        var ended = await logout.Handle(new LogoutCommand(registered.Value.UserId), CancellationToken.None);
        var refresh = await rotate.Handle(new RefreshSessionCommand(registered.Value.RefreshToken), CancellationToken.None);

        ended.IsSuccess.Should().BeTrue();
        refresh.IsSuccess.Should().BeFalse();
        refresh.Errors.Single().Code.Should().Be(ErrorCodes.RefreshTokenInvalid);
    }

    [Fact]
    public async Task ListMatches_WhenAliasesFit_OrdersByDateAndSkipsExpiredTrips()
    {
        var world = new AppHarness();
        var text = new ErrorText();
        var traveler = await world.AddUserAsync("+994501111111");
        var sender = await world.AddUserAsync("+994502222222");
        world.Traveler = traveler;
        await PostTrip(world, traveler.Id, "Baku", "Ganja", new DateOnly(2026, 11, 20));
        var later = world.Results.Trip!.Value;
        await PostTrip(world, traveler.Id, "Baku", "Ganja", new DateOnly(2026, 11, 16));
        var sooner = world.Results.Trip!.Value;
        await PostTrip(world, traveler.Id, "Baku", "Ganja", new DateOnly(2026, 11, 11));
        var expiring = world.Results.Trip!.Value;
        world.Clock.UtcNow = TripExpiry.Compute(expiring.TravelDate);
        var posted = await world.PostSendRequest.Handle(
            new PostSendRequestCommand(sender.Id, "Bakı", "AZ", "Gəncə", "AZ", new DateOnly(2026, 11, 25), "Documents", 2m, null, null, null, null),
            CancellationToken.None);
        var matches = new ListSendRequestMatchesHandler(
            world.SendRequests,
            world.Trips,
            world.Users,
            world.Aliases,
            world.Clock,
            text,
            new MatchingService());

        var result = await matches.Handle(posted.Value.Id, sender.Id, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Select(match => match.Trip.Id).Should().Equal(sooner.Id, later.Id);
        result.Value.Should().OnlyContain(match => match.TravelerPhoneLast4 == "1111");
        result.Value.Should().NotContain(match => match.Trip.Id == expiring.Id);
    }

    [Fact]
    public async Task Close_WhenAlreadyClosed_ReturnsInvalidTransition()
    {
        var world = new AppHarness();
        var text = new ErrorText();
        var sender = await world.AddUserAsync("+994503333333");
        var posted = await world.PostSendRequest.Handle(
            new PostSendRequestCommand(sender.Id, "Bakı", "AZ", "Gəncə", "AZ", new DateOnly(2026, 11, 20), "Documents", 1m, null, null, null, null),
            CancellationToken.None);
        var close = new CloseSendRequestHandler(world.SendRequests, world.Database, text);

        var first = await close.Handle(new CloseSendRequestCommand(posted.Value.Id, sender.Id, "Closed"), CancellationToken.None);
        var second = await close.Handle(new CloseSendRequestCommand(posted.Value.Id, sender.Id, "Closed"), CancellationToken.None);
        var loaded = await new GetSendRequestHandler(world.SendRequests, text).Handle(posted.Value.Id, CancellationToken.None);

        first.IsSuccess.Should().BeTrue();
        second.Errors.Single().Code.Should().Be(ErrorCodes.SendRequestInvalidStatusTransition);
        second.Errors.Single().StatusCode.Should().Be(HttpStatus.UnprocessableEntity);
        loaded.Errors.Single().Code.Should().Be(ErrorCodes.SendRequestNotFound);
    }

    private static async Task PostTrip(AppHarness world, Guid travelerId, string from, string to, DateOnly travelDate)
    {
        world.Results.Trip = await world.PostTrip.Handle(
            new PostTripCommand(
                travelerId,
                from,
                "AZ",
                to,
                "AZ",
                travelDate,
                ["Documents"],
                5m,
                20m,
                "AZN",
                false,
                ["WhatsApp"],
                null,
                null),
            CancellationToken.None);
        world.Results.Trip.IsSuccess.Should().BeTrue(string.Join(",", world.Results.Trip.Errors.Select(error => error.Code)));
    }
}
