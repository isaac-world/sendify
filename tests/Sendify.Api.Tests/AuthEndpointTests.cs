using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Sendify.Api.Tests.Support;
using Sendify.Domain.Common;
using Sendify.Shared;

namespace Sendify.Api.Tests;

[Collection(ApiCollection.Name)]
public sealed class AuthEndpointTests
{
    private readonly SendifyApiFactory _factory;
    private readonly HttpClient _client;

    public AuthEndpointTests(SendifyApiFactory factory)
    {
        _factory = factory;
        _factory.Clock.UtcNow = DateTimeOffset.UtcNow;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Send_WhenPhoneIsValid_ReturnsExpiryWithoutTheCode()
    {
        var phone = PhoneFactory.Next();

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.GetProperty("expiresAt").GetDateTimeOffset().Should().Be(_factory.Clock.UtcNow.Add(OtpPolicy.Lifetime));
        (await response.Content.ReadAsStringAsync()).Should().NotContain(_factory.Otp.CodeFor(phone));
        _factory.Otp.CodeFor(phone).Should().HaveLength(OtpPolicy.CodeLength);
    }

    [Fact]
    public async Task Send_WhenPhoneIsNotE164_Returns400()
    {
        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest("123"));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        ApiJson.Code(body).Should().Be(ErrorCodes.PhoneInvalid);
    }

    [Fact]
    public async Task Send_WhenNumberIsOutsideAzerbaijan_Returns200()
    {
        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest("+14155552671"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SendAndVerify_WhenPhoneIsAlreadyRegistered_SignsInTheSameUser()
    {
        var (phone, first) = await AuthFlow.RegisterAsync(_client, _factory.Otp);

        using var send = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        var sendText = await send.Content.ReadAsStringAsync();
        using var sendDocument = JsonDocument.Parse(sendText);

        send.StatusCode.Should().Be(HttpStatusCode.OK);
        sendDocument.RootElement.EnumerateObject().Select(property => property.Name).Should().Equal("expiresAt");
        sendDocument.RootElement.GetProperty("expiresAt").GetDateTimeOffset()
            .Should().Be(_factory.Clock.UtcNow.Add(OtpPolicy.Lifetime));
        sendText.Should().NotContain(_factory.Otp.CodeFor(phone));
        sendText.Should().NotContain(phone);

        using var verify = await _client.PostAsJsonAsync(
            "/api/v1/auth/otp/verify",
            new VerifyOtpRequest(phone, _factory.Otp.CodeFor(phone)));
        var verifyText = await verify.Content.ReadAsStringAsync();
        var session = JsonSerializer.Deserialize<TokenResponse>(verifyText, JsonSerializerOptions.Web);

        verify.StatusCode.Should().Be(HttpStatusCode.OK);
        session.Should().NotBeNull();
        session!.UserId.Should().Be(first.UserId);
        session.AccessToken.Should().NotBe(first.AccessToken);
        session.RefreshToken.Should().NotBe(first.RefreshToken);
        session.PhoneLast4.Should().Be(phone[^4..]);
        verifyText.Should().NotContain(phone);
    }

    [Fact]
    public async Task Verify_WhenTwoRequestsCreateTheSamePhone_BothReachTheSameUser()
    {
        var phone = PhoneFactory.Next();
        using var sent = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        sent.StatusCode.Should().Be(HttpStatusCode.OK);
        var code = _factory.Otp.CodeFor(phone);

        var firstTask = _client.PostAsJsonAsync("/api/v1/auth/otp/verify", new VerifyOtpRequest(phone, code));
        var secondTask = _client.PostAsJsonAsync("/api/v1/auth/otp/verify", new VerifyOtpRequest(phone, code));
        using var first = await firstTask;
        using var second = await secondTask;
        var outcomes = new[]
        {
            (Status: first.StatusCode, Text: await first.Content.ReadAsStringAsync()),
            (Status: second.StatusCode, Text: await second.Content.ReadAsStringAsync()),
        };

        outcomes.Should().OnlyContain(outcome =>
            outcome.Status == HttpStatusCode.OK || outcome.Status == HttpStatusCode.Unauthorized);
        foreach (var outcome in outcomes)
        {
            outcome.Text.Should().NotContain(phone);
        }

        var created = new List<TokenResponse>();
        foreach (var outcome in outcomes)
        {
            if (outcome.Status == HttpStatusCode.OK)
            {
                var session = JsonSerializer.Deserialize<TokenResponse>(outcome.Text, JsonSerializerOptions.Web);
                session.Should().NotBeNull();
                session!.PhoneLast4.Should().Be(phone[^4..]);
                created.Add(session);
                continue;
            }

            using var problem = JsonDocument.Parse(outcome.Text);
            problem.RootElement.GetProperty("errors")[0].GetProperty("code").GetString()
                .Should().Be(ErrorCodes.OtpAlreadyUsed);
        }

        created.Should().NotBeEmpty();
        created.Select(session => session.UserId).Distinct().Should().ContainSingle();
        if (created.Count == 2)
        {
            created[0].RefreshToken.Should().NotBe(created[1].RefreshToken);
        }
    }

    [Fact]
    public async Task Verify_WhenNoCodeWasSent_Returns401ForAnUnknownPhone()
    {
        var phone = PhoneFactory.Next();

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/verify", new VerifyOtpRequest(phone, "000000"));
        var text = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(text);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        document.RootElement.GetProperty("errors")[0].GetProperty("code").GetString().Should().Be(ErrorCodes.OtpNotFound);
        text.Should().NotContain(phone);
    }

    [Fact]
    public async Task Send_WhenAnExistingPhoneHitsTheHourlyLimit_Returns429()
    {
        var (phone, _) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        for (var attempt = 1; attempt < OtpPolicy.MaxSendsPerWindow; attempt++)
        {
            using var sent = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
            sent.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        ApiJson.Code(body).Should().Be(ErrorCodes.OtpRateLimited);
    }

    [Fact]
    public async Task Send_WhenTheHourlyLimitIsReached_Returns429()
    {
        var phone = PhoneFactory.Next();
        for (var attempt = 0; attempt < OtpPolicy.MaxSendsPerWindow; attempt++)
        {
            using var sent = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
            sent.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var response = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        ApiJson.Code(body).Should().Be(ErrorCodes.OtpRateLimited);
    }

    [Fact]
    public async Task Verify_WhenCodeIsWrong_Returns401AndLocksOnTheThirdAttempt()
    {
        var phone = PhoneFactory.Next();
        using var sent = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        sent.StatusCode.Should().Be(HttpStatusCode.OK);

        var wrongCode = _factory.Otp.CodeFor(phone) == "000000" ? "111111" : "000000";
        for (var attempt = 1; attempt < OtpPolicy.MaxAttempts; attempt++)
        {
            using var wrong = await _client.PostAsJsonAsync("/api/v1/auth/otp/verify", new VerifyOtpRequest(phone, wrongCode));
            var wrongBody = await ApiJson.ReadAsync(wrong);
            wrong.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            ApiJson.Code(wrongBody).Should().Be(ErrorCodes.OtpIncorrect);
        }

        using var locked = await _client.PostAsJsonAsync("/api/v1/auth/otp/verify", new VerifyOtpRequest(phone, wrongCode));
        var lockedBody = await ApiJson.ReadAsync(locked);

        locked.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
        ApiJson.Code(lockedBody).Should().Be(ErrorCodes.OtpLocked);
    }

    [Fact]
    public async Task Verify_WhenCodeIsExpired_Returns401()
    {
        var phone = PhoneFactory.Next();
        var issuedAt = _factory.Clock.UtcNow;
        using var sent = await _client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        sent.StatusCode.Should().Be(HttpStatusCode.OK);
        _factory.Clock.UtcNow = issuedAt.Add(OtpPolicy.Lifetime);

        using var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/otp/verify",
            new VerifyOtpRequest(phone, _factory.Otp.CodeFor(phone)));
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.OtpExpired);
    }

    [Fact]
    public async Task Verify_WhenAcceptLanguageIsAzerbaijani_LocalizesTheError()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/otp/send")
        {
            Content = JsonContent.Create(new SendOtpRequest("nope")),
        };
        request.Headers.AcceptLanguage.ParseAdd("az");

        using var response = await _client.SendAsync(request);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("errors")[0].GetProperty("message").GetString().Should().Be("Telefon nömrəsi düzgün deyil.");
    }

    [Fact]
    public async Task Refresh_WhenTokenWasRotated_RevokesTheReplacement()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        using var first = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshSessionRequest(session.RefreshToken));
        var rotated = await first.Content.ReadFromJsonAsync<TokenResponse>();
        first.StatusCode.Should().Be(HttpStatusCode.OK);
        rotated!.RefreshToken.Should().NotBe(session.RefreshToken);
        rotated.ExpiresAt.Should().Be(_factory.Clock.UtcNow.Add(AuthPolicy.AccessTokenLifetime));

        using var replay = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshSessionRequest(session.RefreshToken));
        var replayBody = await ApiJson.ReadAsync(replay);
        using var replacement = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshSessionRequest(rotated.RefreshToken));
        var replacementBody = await ApiJson.ReadAsync(replacement);

        replay.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(replayBody).Should().Be(ErrorCodes.RefreshTokenReused);
        replacement.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(replacementBody).Should().Be(ErrorCodes.RefreshTokenInvalid);
    }

    [Fact]
    public async Task Logout_WhenAuthenticated_RejectsTheRefreshToken()
    {
        var (_, session) = await AuthFlow.RegisterAsync(_client, _factory.Otp);
        using var logout = await _client.SendAsync(AuthFlow.Request(HttpMethod.Post, "/api/v1/auth/logout", null, session.AccessToken));
        logout.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var refresh = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshSessionRequest(session.RefreshToken));
        var body = await ApiJson.ReadAsync(refresh);

        refresh.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.RefreshTokenInvalid);
    }

    [Fact]
    public async Task Logout_WhenAnonymous_Returns401()
    {
        using var response = await _client.PostAsync("/api/v1/auth/logout", null);
        var body = await ApiJson.ReadAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        ApiJson.Code(body).Should().Be(ErrorCodes.AuthRequired);
    }
}
