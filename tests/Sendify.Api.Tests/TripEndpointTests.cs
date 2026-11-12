using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Sendify.Api.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Shared;

namespace Sendify.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class TripEndpointTests
{
    private readonly SendifyApiFactory _factory;
    private readonly HttpClient _client;

    public TripEndpointTests(SendifyApiFactory factory)
    {
        _factory = factory;
        _factory.Clock.UtcNow = DateTimeOffset.UtcNow;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_WhenAuthenticated_Returns201AndNormalizesTheCity()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var travelDate = Sample.Soon(_factory.Clock);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/trips",
            Sample.Trip(travelDate, from: "  bakı  "),
            session.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith($"/api/v1/trips/{body.GetProperty("id").GetGuid()}");
        body.GetProperty("fromCity").GetString().Should().Be("Bakı");
        body.GetProperty("toCity").GetString().Should().Be("Ganja");
        body.GetProperty("status").GetString().Should().Be("Active");
        body.GetProperty("travelerPhoneLast4").GetString().Should().Be(session.PhoneLast4);
        body.GetProperty("priceAmount").GetDecimal().Should().Be(20m);
        body.GetProperty("priceCurrency").GetString().Should().Be("AZN");
        (await response.Content.ReadAsStringAsync()).Should().NotContain("+994");

        using var loaded = await _client.GetAsync($"/api/v1/trips/{body.GetProperty("id").GetGuid()}");
        loaded.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Post_WhenPriceIsNegotiable_OmitsTheAmount()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/trips",
            Sample.Trip(Sample.Soon(_factory.Clock), negotiable: true),
            session.AccessToken));
        var trip = await response.Content.ReadFromJsonAsync<TripResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        trip!.PriceNegotiable.Should().BeTrue();
        trip.PriceAmount.Should().BeNull();
        trip.PriceCurrency.Should().BeNull();
    }

    [Fact]
    public async Task Post_WhenAnonymous_Returns401()
    {
        using var response = await _client.PostAsJsonAsync("/api/v1/trips", Sample.Trip(Sample.Soon(_factory.Clock)));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.AuthRequired);
    }

    [Fact]
    public async Task Post_WhenEmailChannelHasNoAddress_Returns400()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/trips",
            Sample.Trip(Sample.Soon(_factory.Clock), channel: "Email"),
            session.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(body).Should().Be(ErrorCodes.TripEmailRequired);
    }

    [Fact]
    public async Task Status_WhenOwnerOccupiesAndReactivates_RoundTrips()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostAsync(session.AccessToken);

        using var occupied = await PutStatusAsync(tripId, "Occupied", session.AccessToken);
        var occupiedBody = await ApiJson.ReadAsync(occupied);
        using var active = await PutStatusAsync(tripId, "Active", session.AccessToken);
        var activeBody = await ApiJson.ReadAsync(active);

        occupied.StatusCode.Should().Be(HttpStatusCode.OK);
        occupiedBody.GetProperty("status").GetString().Should().Be("Occupied");
        active.StatusCode.Should().Be(HttpStatusCode.OK);
        activeBody.GetProperty("status").GetString().Should().Be("Active");
    }

    [Fact]
    public async Task Status_WhenCancelled_IsHiddenAndCannotBeReactivated()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostAsync(session.AccessToken);

        using var cancelled = await PutStatusAsync(tripId, "Cancelled", session.AccessToken);
        cancelled.StatusCode.Should().Be(HttpStatusCode.OK);

        using var hidden = await _client.GetAsync($"/api/v1/trips/{tripId}");
        var hiddenBody = await ApiJson.ReadAsync(hidden);
        using var again = await PutStatusAsync(tripId, "Active", session.AccessToken);
        var againBody = await ApiJson.ReadAsync(again);

        hidden.StatusCode.Should().Be(HttpStatusCode.NotFound);
        ApiJson.Code(hiddenBody).Should().Be(ErrorCodes.TripNotFound);
        again.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        ApiJson.Code(againBody).Should().Be(ErrorCodes.TripInvalidStatusTransition);
    }

    [Fact]
    public async Task Status_WhenActorIsNotTheOwner_Returns403()
    {
        var (_, owner) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, other) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostAsync(owner.AccessToken);

        using var response = await PutStatusAsync(tripId, "Occupied", other.AccessToken);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        ApiJson.Code(body).Should().Be(ErrorCodes.TripNotOwner);
    }

    [Fact]
    public async Task Get_WhenMissing_Returns404()
    {
        using var response = await _client.GetAsync($"/api/v1/trips/{Guid.CreateVersion7()}");
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        ApiJson.Code(body).Should().Be(ErrorCodes.TripNotFound);
    }

    [Fact]
    public async Task Status_WhenValueIsUnknown_Returns400()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var tripId = await PostAsync(session.AccessToken);

        using var response = await PutStatusAsync(tripId, "Paused", session.AccessToken);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(body).Should().Be(ErrorCodes.TripStatusChangeInvalid);
    }

    private async Task<Guid> PostAsync(string accessToken)
    {
        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/trips",
            Sample.Trip(Sample.Soon(_factory.Clock)),
            accessToken));
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, body);
        return JsonSerializer.Deserialize<TripResponse>(body, JsonSerializerOptions.Web)!.Id;
    }

    private Task<HttpResponseMessage> PutStatusAsync(Guid tripId, string status, string accessToken) =>
        _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/trips/{tripId}/status",
            new ChangeTripStatusRequest(status),
            accessToken));
}
