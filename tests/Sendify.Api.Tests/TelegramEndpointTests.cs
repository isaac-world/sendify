using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Sendify.Api.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Shared;

namespace Sendify.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class TelegramEndpointTests
{
    private readonly SendifyApiFactory _factory;
    private readonly HttpClient _client;

    public TelegramEndpointTests(SendifyApiFactory factory)
    {
        _factory = factory;
        _factory.Clock.UtcNow = DateTimeOffset.UtcNow;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Telegram_WhenLinkedInitDataIsValid_IssuesTokensAndRefreshCookie()
    {
        using var client = _factory.CreateClient();
        var phone = PhoneFactory.Next();
        var telegramUserId = NextTelegramUserId();
        await RegisterAndLinkAsync(client, phone, telegramUserId);

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/telegram",
            new TelegramAuthRequest(TelegramInitData.Create(telegramUserId, _factory.Clock.UtcNow)));
        var body = await ApiJson.ReadAsync(response);
        var setCookie = CookieHeader(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("linked").GetBoolean().Should().BeTrue();
        body.GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
        body.GetProperty("phoneLast4").GetString().Should().Be(phone[^4..]);
        setCookie.Should().Contain("sendify_refresh_token=");
        setCookie.Should().ContainEquivalentOf("httponly");
        (await response.Content.ReadAsStringAsync()).Should().NotContain(phone);
        body.TryGetProperty("telegramUserId", out _).Should().BeFalse();
    }

    [Fact]
    public async Task Telegram_WhenUserIsUnlinked_ReturnsLinkedFalseWithoutTokens()
    {
        var telegramUserId = NextTelegramUserId();

        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/telegram",
            new TelegramAuthRequest(TelegramInitData.Create(telegramUserId, _factory.Clock.UtcNow)));
        var text = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(text);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        document.RootElement.GetProperty("linked").GetBoolean().Should().BeFalse();
        document.RootElement.GetProperty("accessToken").ValueKind.Should().Be(JsonValueKind.Null);
        text.Should().NotContain("sendify_refresh_token");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task Telegram_WhenInitDataIsMissing_Returns400()
    {
        using var response = await _client.PostAsJsonAsync("/api/v1/auth/telegram", new TelegramAuthRequest(null));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(body).Should().Be(ErrorCodes.TelegramInitDataRequired);
    }

    [Fact]
    public async Task Telegram_WhenInitDataIsTampered_Returns401()
    {
        var initData = TelegramInitData.Create(NextTelegramUserId(), _factory.Clock.UtcNow, hashOverride: new string('d', 64));

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/telegram", new TelegramAuthRequest(initData));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.TelegramInitDataInvalid);
    }

    [Fact]
    public async Task Telegram_WhenInitDataIsExpired_Returns401()
    {
        var initData = TelegramInitData.Create(NextTelegramUserId(), _factory.Clock.UtcNow.AddDays(-2));

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/telegram", new TelegramAuthRequest(initData));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.TelegramInitDataExpired);
    }

    [Fact]
    public async Task Telegram_WhenClientSendsAUserIdWithoutValidInitData_Returns401()
    {
        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/telegram",
            new { initData = "auth_date=1&user=%7B%22id%22%3A1%7D&hash=" + new string('e', 64), telegramUserId = 1 });
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.TelegramInitDataInvalid);
    }

    [Fact]
    public async Task Verify_WhenInitDataIsPresent_LinksTelegramAndAllowsTheSessionBridge()
    {
        using var client = _factory.CreateClient();
        var phone = PhoneFactory.Next();
        var telegramUserId = NextTelegramUserId();
        using var send = await client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        send.StatusCode.Should().Be(HttpStatusCode.OK);
        var initData = TelegramInitData.Create(telegramUserId, _factory.Clock.UtcNow);

        using var verify = await client.PostAsJsonAsync(
            "/api/v1/auth/otp/verify",
            new VerifyOtpRequest(phone, _factory.Otp.CodeFor(phone), initData));
        var session = JsonSerializer.Deserialize<TokenResponse>(await verify.Content.ReadAsStringAsync(), JsonSerializerOptions.Web);

        verify.StatusCode.Should().Be(HttpStatusCode.OK);
        session.Should().NotBeNull();

        using var bridged = await client.PostAsJsonAsync("/api/v1/auth/telegram", new TelegramAuthRequest(initData));
        var body = await ApiJson.ReadAsync(bridged);

        bridged.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("linked").GetBoolean().Should().BeTrue();
        body.GetProperty("userId").GetGuid().Should().Be(session!.UserId);
    }

    private async Task RegisterAndLinkAsync(HttpClient client, string phone, long telegramUserId)
    {
        using var send = await client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        send.StatusCode.Should().Be(HttpStatusCode.OK);
        using var verify = await client.PostAsJsonAsync(
            "/api/v1/auth/otp/verify",
            new VerifyOtpRequest(phone, _factory.Otp.CodeFor(phone), TelegramInitData.Create(telegramUserId, _factory.Clock.UtcNow)));
        verify.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static long NextTelegramUserId() => Random.Shared.NextInt64(1_000_000, 9_000_000_000);

    private static string CookieHeader(HttpResponseMessage response)
    {
        response.Headers.TryGetValues("Set-Cookie", out var values).Should().BeTrue();
        return values!.Single(value => value.StartsWith("sendify_refresh_token=", StringComparison.OrdinalIgnoreCase));
    }
}
