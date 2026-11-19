using Reqnroll;

using Sendify.Application.Common;
using Sendify.Application.Contact;
using Sendify.Application.Registration;
using Sendify.Application.SendRequests;
using Sendify.Application.Tests.Support;
using Sendify.Application.Trips;
using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Services;

namespace Sendify.Application.Tests.Steps;

[Binding]
public sealed class Phase1Steps(AppHarness world)
{
    [Given("a phone number {string} is not registered")]
    public void GivenPhoneIsNotRegistered(string phone) => world.Phone = phone;

    [Given("a registration OTP has been issued for {string}")]
    public async Task GivenOtpIssued(string phone)
    {
        world.Phone = phone;
        await RequestOtp(phone);
        world.Results.Otp!.IsSuccess.Should().BeTrue(string.Join(",", world.Results.Otp.Errors.Select(error => error.Code)));
    }

    [Given("the OTP expiry time has passed")]
    public void GivenOtpExpired()
    {
        var challenge = world.Database.OtpChallenges.Single();
        world.Clock.UtcNow = challenge.ExpiresAt;
    }

    [Given("a user is already registered with phone {string}")]
    public async Task GivenUserRegistered(string phone)
    {
        world.Phone = phone;
        await RequestOtp(phone);
        await SubmitIssuedCode();
        world.Results.Registration!.IsSuccess.Should().BeTrue();
    }

    [When("the sender requests a registration OTP for {string}")]
    public Task WhenRequestOtp(string phone) => RequestOtp(phone);

    [When("the sender submits the issued OTP code")]
    public Task WhenSubmitIssued() => SubmitIssuedCode();

    [When("the sender submits a wrong OTP code 3 times")]
    public async Task WhenSubmitWrongThreeTimes()
    {
        var wrong = WrongCode();
        for (var attempt = 0; attempt < OtpPolicy.MaxAttempts; attempt++)
        {
            await Submit(wrong);
        }
    }

    [Then("a user is created for that phone number")]
    public void ThenUserCreated()
    {
        world.Results.Registration!.IsSuccess.Should().BeTrue();
        world.Database.Users.Should().ContainSingle(user => user.PhoneNumber.Value == world.Phone);
        world.Database.Users.Single().PhoneLast4.Should().Be(world.Phone![^4..]);
    }

    [Then("access and refresh tokens are returned")]
    public void ThenTokensReturned()
    {
        var session = world.Results.Registration!.Value;
        session.AccessToken.Should().NotBeNullOrWhiteSpace();
        session.RefreshToken.Should().NotBeNullOrWhiteSpace();
        session.AccessTokenExpiresAt.Should().Be(world.Clock.UtcNow.Add(AuthPolicy.AccessTokenLifetime));
        session.RefreshTokenExpiresAt.Should().Be(world.Clock.UtcNow.Add(AuthPolicy.RefreshTokenLifetime));
        world.Database.RefreshTokens.Should().ContainSingle();
        world.Database.RefreshTokens.Single().TokenHash.Should().Be(Domain.Entities.RefreshToken.Hash(session.RefreshToken));
    }

    [Then("the same OTP cannot be used again")]
    public async Task ThenOtpCannotBeReused()
    {
        await SubmitIssuedCode();
        world.Results.Registration!.IsSuccess.Should().BeFalse();
        world.Results.Registration.Errors.Should().Contain(error => error.Code == ErrorCodes.OtpAlreadyUsed);
        world.Database.Users.Should().ContainSingle();
    }

    [Then("verification is rejected with code {string}")]
    public void ThenVerificationRejected(string code)
    {
        world.Results.Registration!.IsSuccess.Should().BeFalse();
        world.Results.Registration.Errors.Select(error => error.Code).Should().Equal(code);
    }

    [Then("no user is created")]
    public void ThenNoUser() => world.Database.Users.Should().BeEmpty();

    [Then("submitting the issued OTP code is also rejected")]
    public async Task ThenIssuedAlsoRejected()
    {
        await SubmitIssuedCode();
        world.Results.Registration!.Errors.Select(error => error.Code).Should().Equal(ErrorCodes.OtpLocked);
    }

    [Then("the request is rejected with code {string}")]
    public void ThenRequestRejected(string code)
    {
        world.Results.Otp!.IsSuccess.Should().BeFalse();
        world.Results.Otp.Errors.Select(error => error.Code).Should().Equal(code);
    }

    [Then("no OTP is issued")]
    public void ThenNoOtp()
    {
        world.OtpSender.Sent.Should().BeEmpty();
        world.Database.OtpChallenges.Should().BeEmpty();
    }

    [Then("the existing user remains the only user for that phone")]
    public void ThenOnlyOneUser() =>
        world.Database.Users.Should().ContainSingle(user => user.PhoneNumber.Value == world.Phone);

    [Then("the OTP request is accepted")]
    public void ThenOtpAccepted()
    {
        world.Results.Otp!.IsSuccess.Should().BeTrue();
        world.OtpSender.Sent.Should().NotBeEmpty();
        world.OtpSender.Sent[^1].Phone.Should().Be(world.Phone);
    }

    [Then("a new access token and refresh token are issued for the same user")]
    public void ThenNewTokensForSameUser()
    {
        world.Results.Registration!.IsSuccess.Should().BeTrue();
        var session = world.Results.Registration.Value;
        var user = world.Database.Users.Should().ContainSingle(item => item.PhoneNumber.Value == world.Phone).Subject;
        session.UserId.Should().Be(user.Id);
        session.PhoneLast4.Should().Be(user.PhoneLast4);
        session.AccessToken.Should().NotBeNullOrWhiteSpace();
        session.RefreshToken.Should().NotBeNullOrWhiteSpace();
        session.AccessTokenExpiresAt.Should().Be(world.Clock.UtcNow.Add(AuthPolicy.AccessTokenLifetime));
        session.RefreshTokenExpiresAt.Should().Be(world.Clock.UtcNow.Add(AuthPolicy.RefreshTokenLifetime));
        world.Database.RefreshTokens.Should().HaveCount(2);
        world.Database.RefreshTokens.Should().Contain(token =>
            token.UserId == user.Id && token.TokenHash == Domain.Entities.RefreshToken.Hash(session.RefreshToken));
    }

    [Given("a registered traveler")]
    public async Task GivenTraveler() => world.Traveler = await world.AddUserAsync("+994501234567");

    [When("the traveler posts a trip from {string}, {string} to {string}, {string} on {string} accepting {string} up to {int} kg at {int} {word} via {string}")]
    public async Task WhenPostTrip(
        string fromCity,
        string fromCountry,
        string toCity,
        string toCountry,
        string travelDate,
        string parcelType,
        int weight,
        int amount,
        string currency,
        string channel)
    {
        world.Results.Trip = await world.PostTrip.Handle(
            new PostTripCommand(
                world.Traveler!.Id,
                fromCity,
                fromCountry,
                toCity,
                toCountry,
                DateOnly.Parse(travelDate),
                [parcelType],
                weight,
                amount,
                currency,
                false,
                [channel],
                null,
                null),
            CancellationToken.None);
        if (world.Results.Trip.IsSuccess)
        {
            world.Trip = world.Results.Trip.Value;
        }
    }

    [When("the traveler posts a trip with required fields missing")]
    public async Task WhenPostTripMissing()
    {
        world.Results.Trip = await world.PostTrip.Handle(
            new PostTripCommand(world.Traveler!.Id, null, null, null, null, null, null, null, null, null, true, null, null, null),
            CancellationToken.None);
    }

    [Then("the trip is stored with status {string}")]
    public void ThenTripStatusStored(string status)
    {
        world.Results.Trip!.IsSuccess.Should().BeTrue(Describe(world.Results.Trip));
        world.Results.Trip.Value.Status.Value.ToString().Should().Be(status);
    }

    [Then("the trip is rejected with validation errors")]
    public void ThenTripValidation(Table table)
    {
        world.Results.Trip!.IsSuccess.Should().BeFalse();
        world.Results.Trip.Errors.Select(error => error.Code).Should().BeEquivalentTo(table.Rows.Select(row => row["code"]));
    }

    [Then("the trip is rejected with code {string}")]
    public void ThenTripRejected(string code) =>
        world.Results.Trip!.Errors.Select(error => error.Code).Should().Equal(code);

    [Then("the stored departure city is {string}")]
    public void ThenDeparture(string city) => world.Results.Trip!.Value.FromCity.Value.Should().Be(city);

    [Then("the stored destination city is {string}")]
    public void ThenDestination(string city)
    {
        var stored = world.Results.SendRequest?.IsSuccess == true
            ? world.Results.SendRequest.Value.ToCity.Value
            : world.Results.Trip!.Value.ToCity.Value;
        stored.Should().Be(city);
    }

    [Given("a traveler has an active trip")]
    public async Task GivenActiveTrip() => await GivenTrip(TripStatusChange.Deactivate, occupy: false, cancel: false);

    [Given("a traveler has an occupied trip")]
    public async Task GivenOccupiedTrip()
    {
        await GivenActiveTrip();
        await WhenChange(TripStatusChange.Deactivate, world.Traveler!.Id);
        world.Results.Trip!.IsSuccess.Should().BeTrue();
    }

    [Given("a traveler has a cancelled trip")]
    public async Task GivenCancelledTrip()
    {
        await GivenActiveTrip();
        await WhenChange(TripStatusChange.Cancel, world.Traveler!.Id);
        world.Results.Trip!.IsSuccess.Should().BeTrue();
    }

    [When("the traveler marks the trip occupied")]
    public Task WhenOccupies() => WhenChange(TripStatusChange.Deactivate, world.Traveler!.Id);

    [When("the traveler reactivates the trip")]
    public Task WhenReactivates() => WhenChange(TripStatusChange.Reactivate, world.Traveler!.Id);

    [When("the traveler cancels the trip")]
    public Task WhenCancels() => WhenChange(TripStatusChange.Cancel, world.Traveler!.Id);

    [When("another user marks the trip occupied")]
    public Task WhenOtherOccupies() => WhenChange(TripStatusChange.Deactivate, Guid.CreateVersion7());

    [Then("the trip status is {string}")]
    public void ThenStatusIs(string status) => world.Trip!.Status.Value.ToString().Should().Be(status);

    [Then("the status change is rejected with code {string}")]
    public void ThenStatusRejected(string code)
    {
        world.Results.Trip!.IsSuccess.Should().BeFalse();
        world.Results.Trip.Errors.Select(error => error.Code).Should().Equal(code);
    }

    [Given("a registered sender")]
    public async Task GivenSender() => world.Sender = await world.AddUserAsync("+994551234567");

    [When("the sender posts a request from {string}, {string} to {string}, {string} by {string} for {string} weighing {int} kg")]
    public async Task WhenPostRequest(
        string fromCity,
        string fromCountry,
        string toCity,
        string toCountry,
        string deadline,
        string parcelType,
        int weight)
    {
        world.Results.SendRequest = await world.PostSendRequest.Handle(
            new PostSendRequestCommand(
                world.Sender!.Id,
                fromCity,
                fromCountry,
                toCity,
                toCountry,
                DateOnly.Parse(deadline),
                parcelType,
                weight,
                null,
                null,
                null,
                null),
            CancellationToken.None);
    }

    [When("the sender posts a request with required fields missing")]
    public async Task WhenPostRequestMissing()
    {
        world.Results.SendRequest = await world.PostSendRequest.Handle(
            new PostSendRequestCommand(world.Sender!.Id, null, null, null, null, null, null, null, null, null, null, null),
            CancellationToken.None);
    }

    [Then("the send request is stored with status {string}")]
    public void ThenRequestStored(string status)
    {
        world.Results.SendRequest!.IsSuccess.Should().BeTrue(Describe(world.Results.SendRequest));
        world.Results.SendRequest.Value.Status.Value.ToString().Should().Be(status);
    }

    [Then("the send request is rejected with validation errors")]
    public void ThenRequestValidation(Table table)
    {
        world.Results.SendRequest!.IsSuccess.Should().BeFalse();
        world.Results.SendRequest.Errors.Select(error => error.Code).Should().BeEquivalentTo(table.Rows.Select(row => row["code"]));
    }

    [Then("the send request is rejected with code {string}")]
    public void ThenRequestCode(string code) =>
        world.Results.SendRequest!.Errors.Select(error => error.Code).Should().Equal(code);

    [Then("the stored origin city is {string}")]
    public void ThenOrigin(string city) => world.Results.SendRequest!.Value.FromCity.Value.Should().Be(city);

    [Given("an active trip from {string} to {string} on {string} accepting {string} up to {int} kg")]
    public void GivenActiveMatchTrip(string from, string to, string date, string parcelType, int weight) =>
        world.Trip = CreateTrip(from, to, date, parcelType, weight, occupy: false);

    [Given("an occupied trip from {string} to {string} on {string} accepting {string} up to {int} kg")]
    public void GivenOccupiedMatchTrip(string from, string to, string date, string parcelType, int weight) =>
        world.Trip = CreateTrip(from, to, date, parcelType, weight, occupy: true);

    [Given("an open send request from {string} to {string} by {string} for {string} weighing {int} kg")]
    public void GivenOpenMatchRequest(string from, string to, string deadline, string parcelType, int weight) =>
        world.SendRequest = CreateRequest(from, to, deadline, parcelType, weight, close: false);

    [Given("a closed send request from {string} to {string} by {string} for {string} weighing {int} kg")]
    public void GivenClosedMatchRequest(string from, string to, string deadline, string parcelType, int weight) =>
        world.SendRequest = CreateRequest(from, to, deadline, parcelType, weight, close: true);

    [When("the matching engine runs")]
    public async Task WhenMatchingRuns() =>
        world.Results.Match = await world.EvaluateMatch.Handle(world.Trip!, world.SendRequest!, CancellationToken.None);

    [Then("the trip matches the send request")]
    public void ThenMatches()
    {
        world.Results.Match!.IsSuccess.Should().BeTrue();
        world.Results.Match.Value.IsMatch.Should().BeTrue();
    }

    [Then("the trip does not match the send request")]
    public void ThenDoesNotMatch()
    {
        world.Results.Match!.Value.IsMatch.Should().BeFalse();
    }

    [Given("the city alias catalogue is loaded")]
    public void GivenCatalogue() => world.Database.CityAliases.Should().NotBeEmpty();

    [When("the cities {string} and {string} are resolved")]
    public void WhenCitiesResolved(string left, string right)
    {
        var catalogue = CityCatalogue.FromAliases(world.Database.CityAliases);
        world.ResolvedLeft = catalogue.Resolve(left).Value;
        world.ResolvedRight = catalogue.Resolve(right).Value;
    }

    [Then("both cities resolve to {string}")]
    public void ThenBothResolve(string canonical)
    {
        world.ResolvedLeft.Should().Be(canonical);
        world.ResolvedRight.Should().Be(canonical);
    }

    [Given("a sender has an open request that matches an active trip offering {string}")]
    public async Task GivenMatchingActiveContact(string channel) =>
        await GivenContactPair(channel, occupy: false, matching: true);

    [Given("a sender has an open request that does not match an active trip offering {string}")]
    public async Task GivenNonMatchingContact(string channel) =>
        await GivenContactPair(channel, occupy: false, matching: false);

    [Given("a sender has an open request that matches an occupied trip offering {string}")]
    public async Task GivenOccupiedContact(string channel) =>
        await GivenContactPair(channel, occupy: true, matching: true);

    [When("the sender contacts the traveler on {string}")]
    public async Task WhenContact(string channel)
    {
        world.Results.Contact = await world.InitiateContact.Handle(
            new InitiateContactCommand(world.Sender!.Id, world.Trip!.Id, world.SendRequest!.Id, channel),
            CancellationToken.None);
    }

    [Then("a contact event is logged")]
    public void ThenContactLogged()
    {
        world.Results.Contact!.IsSuccess.Should().BeTrue(Describe(world.Results.Contact));
        world.Database.ContactEvents.Should().ContainSingle();
        var contactEvent = world.Database.ContactEvents.Single();
        contactEvent.SenderId.Should().Be(world.Sender!.Id);
        contactEvent.TravelerId.Should().Be(world.Traveler!.Id);
        contactEvent.TripId.Should().Be(world.Trip!.Id);
        contactEvent.SendRequestId.Should().Be(world.SendRequest!.Id);
        contactEvent.Channel.Should().Be(ContactChannel.WhatsApp);
        contactEvent.OccurredAt.Should().Be(world.Clock.UtcNow);
    }

    [Then("the deeplink is {string}")]
    public void ThenDeeplink(string deeplink) => world.Results.Contact!.Value.Deeplink.Should().Be(deeplink);

    [Then("contact is rejected with status {int}")]
    public void ThenContactStatus(int status)
    {
        world.Results.Contact!.IsSuccess.Should().BeFalse();
        world.Results.Contact.Errors.Should().ContainSingle().Which.StatusCode.Should().Be(status);
        world.Database.ContactEvents.Should().BeEmpty();
    }

    private async Task RequestOtp(string phone)
    {
        world.Phone = phone;
        world.Results.Otp = await world.RequestOtp.Handle(new RequestRegistrationOtpCommand(phone), CancellationToken.None);
    }

    private async Task SubmitIssuedCode() => await Submit(world.OtpSender.LastCode!);

    private async Task Submit(string code) =>
        world.Results.Registration = await world.VerifyOtp.Handle(
            new VerifyRegistrationOtpCommand(world.Phone, code),
            CancellationToken.None);

    private string WrongCode()
    {
        var issued = int.Parse(world.OtpSender.LastCode!, System.Globalization.CultureInfo.InvariantCulture);
        return OtpIssuer.Format((issued + 1) % 1_000_000);
    }

    private async Task GivenTrip(TripStatusChange change, bool occupy, bool cancel)
    {
        world.Traveler = await world.AddUserAsync("+994501234567");
        world.Results.Trip = await world.PostTrip.Handle(ValidTrip(world.Traveler.Id), CancellationToken.None);
        world.Results.Trip.IsSuccess.Should().BeTrue(Describe(world.Results.Trip));
        world.Trip = world.Results.Trip.Value;
        _ = change;
        _ = occupy;
        _ = cancel;
    }

    private async Task WhenChange(TripStatusChange change, Guid actorId)
    {
        world.Results.Trip = await world.ChangeTripStatus.Handle(
            new ChangeTripStatusCommand(world.Trip!.Id, actorId, change),
            CancellationToken.None);
        if (world.Results.Trip.IsSuccess)
        {
            world.Trip = world.Results.Trip.Value;
        }
    }

    private static PostTripCommand ValidTrip(Guid travelerId) => new(
        travelerId,
        "Tbilisi",
        "GE",
        "Istanbul",
        "TR",
        new DateOnly(2026, 12, 15),
        ["Documents"],
        5m,
        20m,
        "AZN",
        false,
        ["WhatsApp"],
        null,
        null);

    private Domain.Entities.Trip CreateTrip(string from, string to, string date, string parcelType, int weight, bool occupy)
    {
        var result = Domain.Entities.Trip.Post(
            Guid.CreateVersion7(),
            from,
            "GE",
            to,
            "TR",
            DateOnly.Parse(date),
            [parcelType],
            weight,
            20m,
            "AZN",
            false,
            ["WhatsApp"],
            null,
            null,
            DateOnly.FromDateTime(world.Clock.UtcNow.UtcDateTime),
            world.Clock.UtcNow);
        result.IsSuccess.Should().BeTrue(result.IsFailure ? string.Join(",", result.Errors.Select(error => error.Code)) : string.Empty);
        if (occupy)
        {
            result.Value.Deactivate(result.Value.TravelerId);
        }

        return result.Value;
    }

    private Domain.Entities.SendRequest CreateRequest(string from, string to, string deadline, string parcelType, int weight, bool close)
    {
        var result = Domain.Entities.SendRequest.Post(
            Guid.CreateVersion7(),
            from,
            "GE",
            to,
            "TR",
            DateOnly.Parse(deadline),
            parcelType,
            weight,
            null,
            null,
            null,
            null,
            DateOnly.FromDateTime(world.Clock.UtcNow.UtcDateTime),
            world.Clock.UtcNow);
        result.IsSuccess.Should().BeTrue(result.IsFailure ? string.Join(",", result.Errors.Select(error => error.Code)) : string.Empty);
        if (close)
        {
            result.Value.Close();
        }

        return result.Value;
    }

    private async Task GivenContactPair(string channel, bool occupy, bool matching)
    {
        world.Traveler = await world.AddUserAsync("+994501234567");
        world.Sender = await world.AddUserAsync("+994551234567");
        var tripResult = await world.PostTrip.Handle(
            new PostTripCommand(
                world.Traveler.Id,
                "Tbilisi",
                "GE",
                "Istanbul",
                "TR",
                new DateOnly(2026, 12, 15),
                ["Documents"],
                5m,
                20m,
                "AZN",
                false,
                [channel],
                null,
                null),
            CancellationToken.None);
        tripResult.IsSuccess.Should().BeTrue(Describe(tripResult));
        world.Trip = tripResult.Value;
        if (occupy)
        {
            world.Trip.Deactivate(world.Traveler.Id);
        }

        var requestResult = await world.PostSendRequest.Handle(
            new PostSendRequestCommand(
                world.Sender.Id,
                matching ? "Tbilisi" : "Baku",
                "AZ",
                "Istanbul",
                "TR",
                new DateOnly(2026, 12, 20),
                "Documents",
                2m,
                null,
                null,
                null,
                null),
            CancellationToken.None);
        requestResult.IsSuccess.Should().BeTrue(Describe(requestResult));
        world.SendRequest = requestResult.Value;
    }

    private static string Describe<T>(AppResult<T> result) =>
        result.IsSuccess ? string.Empty : string.Join(",", result.Errors.Select(error => error.Code));
}
