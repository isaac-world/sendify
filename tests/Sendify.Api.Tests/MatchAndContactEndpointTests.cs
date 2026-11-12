using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sendify.Api.Tests.Support;
using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Domain.Services;
using Sendify.Shared;

namespace Sendify.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class MatchAndContactEndpointTests
{
    private readonly SendifyApiFactory _factory;
    private readonly HttpClient _client;

    public MatchAndContactEndpointTests(SendifyApiFactory factory)
    {
        _factory = factory;
        _factory.Clock.UtcNow = DateTimeOffset.UtcNow;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Matches_WhenAliasesFit_AreOrderedAndSkipMismatches()
    {
        var (_, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var route = Route();
        var sooner = await PostTripAsync(traveler.AccessToken, Sample.Soon(_factory.Clock), 5m, route);
        var later = await PostTripAsync(traveler.AccessToken, Sample.Later(_factory.Clock), 5m, route);
        var heavy = await PostSendAsync(sender.AccessToken, 9m, route);
        var fitting = await PostSendAsync(sender.AccessToken, 2m, route);

        using var senderView = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            $"/api/v1/send-requests/{fitting}/matches",
            null,
            sender.AccessToken));
        var senderMatches = await senderView.Content.ReadFromJsonAsync<TripResponse[]>();
        using var heavyView = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            $"/api/v1/send-requests/{heavy}/matches",
            null,
            sender.AccessToken));
        var heavyMatches = await heavyView.Content.ReadFromJsonAsync<TripResponse[]>();
        using var travelerView = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            $"/api/v1/trips/{sooner}/matches",
            null,
            traveler.AccessToken));
        var travelerMatches = await travelerView.Content.ReadFromJsonAsync<SendRequestResponse[]>();

        senderView.StatusCode.Should().Be(HttpStatusCode.OK);
        senderMatches!.Select(match => match.Id).Should().Equal(sooner, later);
        senderMatches.Should().OnlyContain(match => match.TravelerPhoneLast4 == traveler.PhoneLast4 && match.Status == "Active");
        heavyView.StatusCode.Should().Be(HttpStatusCode.OK);
        heavyMatches.Should().BeEmpty();
        travelerView.StatusCode.Should().Be(HttpStatusCode.OK);
        travelerMatches!.Select(match => match.Id).Should().Contain(fitting);
        travelerMatches.Should().NotContain(match => match.Id == heavy);

        using var closed = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/send-requests/{fitting}/status",
            new ChangeSendRequestStatusRequest("Closed"),
            sender.AccessToken));
        closed.StatusCode.Should().Be(HttpStatusCode.OK);
        using var afterClose = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            $"/api/v1/trips/{sooner}/matches",
            null,
            traveler.AccessToken));
        var remaining = await afterClose.Content.ReadFromJsonAsync<SendRequestResponse[]>();
        remaining.Should().NotContain(match => match.Id == fitting);
    }

    [Fact]
    public async Task Matches_WhenTripIsOccupiedOrExpired_AreHiddenUntilReactivation()
    {
        var (_, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var route = Route();
        var travelDate = Sample.Soon(_factory.Clock);
        var tripId = await PostTripAsync(traveler.AccessToken, travelDate, 5m, route);
        var requestId = await PostSendAsync(sender.AccessToken, 1m, route);

        using var occupied = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/trips/{tripId}/status",
            new ChangeTripStatusRequest("Occupied"),
            traveler.AccessToken));
        occupied.StatusCode.Should().Be(HttpStatusCode.OK);
        (await MatchTripIdsAsync(requestId, sender.AccessToken)).Should().BeEmpty();

        using var reactivated = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/trips/{tripId}/status",
            new ChangeTripStatusRequest("Active"),
            traveler.AccessToken));
        reactivated.StatusCode.Should().Be(HttpStatusCode.OK);
        (await MatchTripIdsAsync(requestId, sender.AccessToken)).Should().Equal(tripId);

        _factory.Clock.UtcNow = TripExpiry.Compute(travelDate);
        (await MatchTripIdsAsync(requestId, sender.AccessToken)).Should().BeEmpty();

        using var stillThere = await _client.GetAsync($"/api/v1/trips/{tripId}");
        stillThere.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Matches_WhenActorIsNotTheOwner_Returns403()
    {
        var (_, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, stranger) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var route = Route();
        var tripId = await PostTripAsync(traveler.AccessToken, Sample.Soon(_factory.Clock), 5m, route);
        var requestId = await PostSendAsync(sender.AccessToken, 1m, route);

        using var trips = await _client.SendAsync(AuthFlow.Request(HttpMethod.Get, $"/api/v1/send-requests/{requestId}/matches", null, stranger.AccessToken));
        var tripProblem = await ApiJson.ReadAsync(trips);
        using var requests = await _client.SendAsync(AuthFlow.Request(HttpMethod.Get, $"/api/v1/trips/{tripId}/matches", null, stranger.AccessToken));
        var requestProblem = await ApiJson.ReadAsync(requests);

        trips.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        ApiJson.Code(tripProblem).Should().Be(ErrorCodes.SendRequestNotOwner);
        requests.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        ApiJson.Code(requestProblem).Should().Be(ErrorCodes.TripNotOwner);
    }

    [Fact]
    public async Task Contact_WhenChannelsAreOffered_PersistsTheEventAndReturnsDeeplinks()
    {
        var (travelerPhone, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostTripAsync(
            traveler.AccessToken,
            Sample.Soon(_factory.Clock),
            weight: 5m,
            channels: ["WhatsApp", "Telegram", "Sms", "Call", "Email"],
            email: "traveler@example.com");
        var requestId = await PostSendAsync(sender.AccessToken, weight: 1m);
        var digits = travelerPhone.TrimStart('+');

        var links = new Dictionary<string, string>
        {
            ["WhatsApp"] = "https://wa.me/" + digits,
            ["Telegram"] = "https://t.me/+" + digits,
            ["Sms"] = "sms:" + travelerPhone,
            ["Call"] = "tel:" + travelerPhone,
            ["Email"] = "mailto:traveler@example.com",
        };

        foreach (var (channel, link) in links)
        {
            using var response = await _client.SendAsync(AuthFlow.Request(
                HttpMethod.Post,
                "/api/v1/contact-events",
                new CreateContactEventRequest(tripId, requestId, channel),
                sender.AccessToken));
            var body = await response.Content.ReadFromJsonAsync<ContactEventResponse>();
            response.StatusCode.Should().Be(HttpStatusCode.Created);
            body!.Channel.Should().Be(channel);
            body.Deeplink.Should().Be(link);
            response.Headers.Location!.ToString().Should().EndWith($"/api/v1/contact-events/{body.Id}");
        }

        await using var scope = _factory.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<IContactEventRepository>()
            .ListForTripAsync(tripId, CancellationToken.None);
        stored.Should().HaveCount(links.Count);
        stored.Select(contact => contact.Channel.ToString()).Should().BeEquivalentTo(links.Keys);
        stored.Should().OnlyContain(contact =>
            contact.SenderId == sender.UserId
            && contact.TravelerId == traveler.UserId
            && contact.TripId == tripId
            && contact.SendRequestId == requestId);
    }

    [Fact]
    public async Task Contact_WhenTripIsOccupied_Returns422()
    {
        var (_, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostTripAsync(traveler.AccessToken, Sample.Soon(_factory.Clock), weight: 5m);
        var requestId = await PostSendAsync(sender.AccessToken, weight: 1m);
        using var occupied = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/trips/{tripId}/status",
            new ChangeTripStatusRequest("Occupied"),
            traveler.AccessToken));
        occupied.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/contact-events",
            new CreateContactEventRequest(tripId, requestId, "WhatsApp"),
            sender.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        ApiJson.Code(body).Should().Be(ErrorCodes.ContactTripUnavailable);
    }

    [Fact]
    public async Task Contact_WhenSenderDoesNotOwnTheRequest_Returns403()
    {
        var (_, traveler) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, stranger) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostTripAsync(traveler.AccessToken, Sample.Soon(_factory.Clock), weight: 5m);
        var requestId = await PostSendAsync(sender.AccessToken, weight: 1m);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/contact-events",
            new CreateContactEventRequest(tripId, requestId, "WhatsApp"),
            stranger.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        ApiJson.Code(body).Should().Be(ErrorCodes.ContactForbidden);
    }

    [Fact]
    public async Task Contact_WhenChannelIsUnknown_Returns400()
    {
        var (_, sender) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/contact-events",
            new CreateContactEventRequest(Guid.CreateVersion7(), Guid.CreateVersion7(), "SmokeSignal"),
            sender.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(body).Should().Be(ErrorCodes.ContactChannelInvalid);
    }

    [Fact]
    public async Task OpenApi_WhenRequested_ListsTheProductRoutes()
    {
        using var document = await _client.GetAsync("/openapi/v1.json");
        var json = await document.Content.ReadAsStringAsync();

        document.StatusCode.Should().Be(HttpStatusCode.OK);
        json.Should().Contain("/api/v1/auth/otp/send");
        json.Should().Contain("/api/v1/auth/otp/verify");
        json.Should().Contain("/api/v1/auth/refresh");
        json.Should().Contain("/api/v1/trips/{id}/matches");
        json.Should().Contain("/api/v1/send-requests/{id}/matches");
        json.Should().Contain("/api/v1/contact-events");

        using var swagger = await _client.GetAsync("/swagger/index.html");
        swagger.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private async Task<IReadOnlyList<Guid>> MatchTripIdsAsync(Guid requestId, string accessToken)
    {
        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            $"/api/v1/send-requests/{requestId}/matches",
            null,
            accessToken));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var matches = await response.Content.ReadFromJsonAsync<TripResponse[]>();
        return matches!.Select(match => match.Id).ToArray();
    }

    private static (string From, string To) Route()
    {
        var mark = Guid.NewGuid().ToString("N")[..8];
        return ("From" + mark, "To" + mark);
    }

    private async Task<Guid> PostTripAsync(
        string accessToken,
        DateOnly travelDate,
        decimal weight,
        (string From, string To)? route = null,
        IReadOnlyList<string>? channels = null,
        string? email = null)
    {
        var body = Sample.Trip(
            travelDate,
            from: route?.From ?? "Baku",
            to: route?.To ?? "Ganja",
            weight: weight,
            channel: channels?.FirstOrDefault() ?? "WhatsApp",
            email: email);
        if (channels is not null)
        {
            body = body with { ContactChannels = channels };
        }

        using var response = await _client.SendAsync(AuthFlow.Request(HttpMethod.Post, "/api/v1/trips", body, accessToken));
        var json = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, json);
        return JsonSerializer.Deserialize<TripResponse>(json, JsonSerializerOptions.Web)!.Id;
    }

    private async Task<Guid> PostSendAsync(string accessToken, decimal weight, (string From, string To)? route = null)
    {
        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/send-requests",
            Sample.Send(
                Sample.Deadline(_factory.Clock),
                from: route?.From ?? "Bakı",
                to: route?.To ?? "Gəncə",
                weight: weight),
            accessToken));
        var json = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, json);
        return JsonSerializer.Deserialize<SendRequestResponse>(json, JsonSerializerOptions.Web)!.Id;
    }
}
