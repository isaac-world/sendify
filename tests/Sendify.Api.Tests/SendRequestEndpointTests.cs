using System.Net;
using System.Text.Json;

using Sendify.Api.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Shared;

namespace Sendify.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class SendRequestEndpointTests
{
    private readonly SendifyApiFactory _factory;
    private readonly HttpClient _client;

    public SendRequestEndpointTests(SendifyApiFactory factory)
    {
        _factory = factory;
        _factory.Clock.UtcNow = DateTimeOffset.UtcNow;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_WhenAuthenticated_Returns201WithNormalizedCitiesAndDimensions()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/send-requests",
            Sample.Send(Sample.Deadline(_factory.Clock), from: "ganja", to: "baku"),
            session.AccessToken));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        body.GetProperty("fromCity").GetString().Should().Be("Ganja");
        body.GetProperty("toCity").GetString().Should().Be("Baku");
        body.GetProperty("status").GetString().Should().Be("Open");
        body.GetProperty("lengthCm").GetDecimal().Should().Be(10m);
        body.GetProperty("parcelType").GetString().Should().Be("Documents");
        response.Headers.Location!.ToString().Should().EndWith($"/api/v1/send-requests/{body.GetProperty("id").GetGuid()}");

        using var loaded = await _client.GetAsync($"/api/v1/send-requests/{body.GetProperty("id").GetGuid()}");
        loaded.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Post_WhenWeightIsMissing_Returns400()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var body = Sample.Send(Sample.Deadline(_factory.Clock)) with { WeightKg = null };

        using var response = await _client.SendAsync(AuthFlow.Request(HttpMethod.Post, "/api/v1/send-requests", body, session.AccessToken));
        var problem = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(problem).Should().Be(ErrorCodes.SendRequestWeightRequired);
    }

    [Fact]
    public async Task Status_WhenOwnerCloses_HidesTheRequestAndRejectsASecondClose()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var id = await PostAsync(session.AccessToken);

        using var closed = await PutStatusAsync(id, "Closed", session.AccessToken);
        closed.StatusCode.Should().Be(HttpStatusCode.OK);

        using var hidden = await _client.GetAsync($"/api/v1/send-requests/{id}");
        var hiddenBody = await ApiJson.ReadAsync(hidden);
        using var again = await PutStatusAsync(id, "Closed", session.AccessToken);
        var againBody = await ApiJson.ReadAsync(again);

        hidden.StatusCode.Should().Be(HttpStatusCode.NotFound);
        ApiJson.Code(hiddenBody).Should().Be(ErrorCodes.SendRequestNotFound);
        again.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        ApiJson.Code(againBody).Should().Be(ErrorCodes.SendRequestInvalidStatusTransition);
    }

    [Fact]
    public async Task Status_WhenValueIsNotClosed_Returns422()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var id = await PostAsync(session.AccessToken);

        using var response = await PutStatusAsync(id, "Open", session.AccessToken);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        ApiJson.Code(body).Should().Be(ErrorCodes.SendRequestInvalidStatusTransition);
    }

    [Fact]
    public async Task Status_WhenActorIsNotTheOwner_Returns403()
    {
        var (_, owner) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, other) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var id = await PostAsync(owner.AccessToken);

        using var response = await PutStatusAsync(id, "Closed", other.AccessToken);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        ApiJson.Code(body).Should().Be(ErrorCodes.SendRequestNotOwner);
    }

    private async Task<Guid> PostAsync(string accessToken)
    {
        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/send-requests",
            Sample.Send(Sample.Deadline(_factory.Clock)),
            accessToken));
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, body);
        return JsonSerializer.Deserialize<SendRequestResponse>(body, JsonSerializerOptions.Web)!.Id;
    }

    private Task<HttpResponseMessage> PutStatusAsync(Guid id, string status, string accessToken) =>
        _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/send-requests/{id}/status",
            new ChangeSendRequestStatusRequest(status),
            accessToken));
}
