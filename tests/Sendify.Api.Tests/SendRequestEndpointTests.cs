using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;

using Sendify.Api.Tests.Support;
using Sendify.Application.Abstractions;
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
    public async Task List_WhenAnonymous_Returns401()
    {
        using var response = await _client.GetAsync("/api/v1/send-requests");
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.AuthRequired);
    }

    [Fact]
    public async Task List_WhenCallerHasNone_ReturnsEmptyArray()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            "/api/v1/send-requests",
            null,
            session.AccessToken));
        var requests = await response.Content.ReadFromJsonAsync<SendRequestResponse[]>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        requests.Should().BeEmpty();
    }

    [Fact]
    public async Task List_WhenCallerHasRequests_ReturnsOwnRequestsInEveryStatusWithoutLeakingContact()
    {
        var (phone, owner) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var (_, other) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        var today = BakuTime.Today(_factory.Clock.UtcNow);
        var laterDeadline = today.AddDays(12);
        var soonerDeadline = today.AddDays(6);

        var later = await PostSendAsync(owner.AccessToken, laterDeadline);
        var matched = await PostSendAsync(owner.AccessToken, soonerDeadline);
        var closed = await PostSendAsync(owner.AccessToken, soonerDeadline);
        await PostSendAsync(other.AccessToken, laterDeadline);

        await MarkMatchedAsync(matched);
        using var close = await PutStatusAsync(closed, "Closed", owner.AccessToken);
        close.StatusCode.Should().Be(HttpStatusCode.OK);

        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Get,
            "/api/v1/send-requests",
            null,
            owner.AccessToken));
        var raw = await response.Content.ReadAsStringAsync();
        var requests = JsonSerializer.Deserialize<SendRequestResponse[]>(raw, JsonSerializerOptions.Web);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        requests.Should().NotBeNull();
        requests!.Select(request => request.Id).Should().Equal(
            new[] { later }.Concat(new[] { matched, closed }.OrderBy(id => id)));
        requests.Select(request => request.Status).Should().Contain(["Open", "Matched", "Closed"]);
        requests.Should().OnlyContain(request => request.SenderId == owner.UserId);
        raw.Should().NotContain(phone);
        raw.Should().NotContain(phone.TrimStart('+'));
        raw.Should().NotContain("+994");
        raw.Should().NotContain("@");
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

    private Task<Guid> PostAsync(string accessToken) =>
        PostSendAsync(accessToken, Sample.Deadline(_factory.Clock));

    private async Task<Guid> PostSendAsync(string accessToken, DateOnly deadline)
    {
        using var response = await _client.SendAsync(AuthFlow.Request(
            HttpMethod.Post,
            "/api/v1/send-requests",
            Sample.Send(deadline),
            accessToken));
        var body = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, body);
        return JsonSerializer.Deserialize<SendRequestResponse>(body, JsonSerializerOptions.Web)!.Id;
    }

    private async Task MarkMatchedAsync(Guid sendRequestId)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var requests = scope.ServiceProvider.GetRequiredService<ISendRequestRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var request = await requests.GetByIdAsync(sendRequestId, CancellationToken.None);
        request.Should().NotBeNull();
        request!.MarkMatched();
        await unitOfWork.SaveChangesAsync(CancellationToken.None);
    }

    private Task<HttpResponseMessage> PutStatusAsync(Guid id, string status, string accessToken) =>
        _client.SendAsync(AuthFlow.Request(
            HttpMethod.Put,
            $"/api/v1/send-requests/{id}/status",
            new ChangeSendRequestStatusRequest(status),
            accessToken));
}
