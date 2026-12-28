using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;
using Sendify.Shared;

using Testcontainers.PostgreSql;

namespace Sendify.Api.Tests.Support;

public sealed class MutableClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class CapturingOtpSender : IOtpSender
{
    private readonly Dictionary<string, string> _codes = [];

    public Task SendAsync(PhoneNumber phoneNumber, string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _codes[phoneNumber.Value] = code;
        return Task.CompletedTask;
    }

    public string CodeFor(string phone) => _codes[phone];
}

public static class TestKeys
{
    public static string Phone { get; } = Convert.ToBase64String(Encoding.ASCII.GetBytes("0123456789abcdef0123456789abcdef"));

    public static string Lookup { get; } = Convert.ToBase64String(Encoding.ASCII.GetBytes("abcdef0123456789abcdef0123456789"));

    public static string Jwt { get; } = Convert.ToBase64String(Encoding.ASCII.GetBytes("fedcba9876543210fedcba9876543210"));

    public static string TelegramBot { get; } = "123456:TEST-TELEGRAM-BOT-TOKEN";
}

public static class PhoneFactory
{
    private static int _sequence = 1_000_000;

    public static string Next()
    {
        var value = Interlocked.Increment(ref _sequence);
        return "+99450" + value.ToString("0000000", CultureInfo.InvariantCulture);
    }
}

public static class Sample
{
    public static DateOnly Soon(IClock clock) => BakuTime.Today(clock.UtcNow).AddDays(3);

    public static DateOnly Later(IClock clock) => BakuTime.Today(clock.UtcNow).AddDays(8);

    public static DateOnly Deadline(IClock clock) => BakuTime.Today(clock.UtcNow).AddDays(12);

    public static PostTripBody Trip(
        DateOnly travelDate,
        string from = "Baku",
        string to = "Ganja",
        decimal weight = 5m,
        string channel = "WhatsApp",
        string? email = null,
        bool negotiable = false) =>
        new(
            from,
            "AZ",
            to,
            "AZ",
            travelDate,
            ["Documents"],
            weight,
            negotiable ? null : 20m,
            negotiable ? null : "AZN",
            negotiable,
            [channel],
            "window seat",
            email);

    public static PostSendRequestBody Send(
        DateOnly deadline,
        string from = "Bakı",
        string to = "Gəncə",
        decimal weight = 2m,
        string parcelType = "Documents") =>
        new(from, "AZ", to, "AZ", deadline, parcelType, weight, 10m, 20m, 5m, "papers");
}

public static class ApiJson
{
    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        try
        {
            using var document = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            return document.RootElement.Clone();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(body, exception);
        }
    }

    public static string Code(JsonElement problem) =>
        problem.GetProperty("errors")[0].GetProperty("code").GetString()!;
}

public static class AuthFlow
{
    public static async Task<(string Phone, TokenResponse Session)> RegisterAsync(
        HttpClient client,
        CapturingOtpSender otp,
        string? phone = null)
    {
        phone ??= PhoneFactory.Next();
        using var send = await client.PostAsJsonAsync("/api/v1/auth/otp/send", new SendOtpRequest(phone));
        var sendBody = await send.Content.ReadAsStringAsync();
        send.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, sendBody);
        sendBody.Should().NotContain(otp.CodeFor(phone));

        using var verify = await client.PostAsJsonAsync(
            "/api/v1/auth/otp/verify",
            new VerifyOtpRequest(phone, otp.CodeFor(phone)));
        var verifyBody = await verify.Content.ReadAsStringAsync();
        verify.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, verifyBody);
        var session = JsonSerializer.Deserialize<TokenResponse>(verifyBody, JsonSerializerOptions.Web);
        session.Should().NotBeNull();
        session!.PhoneLast4.Should().Be(phone[^4..]);
        session.AccessToken.Should().NotContain(phone);
        session.RefreshToken.Should().NotContain(phone);
        return (phone, session);
    }

    public static HttpRequestMessage Request(HttpMethod method, string url, object? body, string? accessToken)
    {
        var message = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            message.Content = JsonContent.Create(body);
        }

        if (accessToken is not null)
        {
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return message;
    }
}

[CollectionDefinition(ApiCollection.Name)]
public sealed class ApiCollection : ICollectionFixture<SendifyApiFactory>
{
    public const string Name = "SendifyApi";
}

public sealed class SendifyApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16.15-alpine").Build();

    public CapturingOtpSender Otp { get; } = new();

    public MutableClock Clock { get; } = new();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("SENDIFY_PHONE_ENCRYPTION_KEY", TestKeys.Phone);
        builder.UseSetting("SENDIFY_PHONE_LOOKUP_KEY", TestKeys.Lookup);
        builder.UseSetting("SENDIFY_JWT_SIGNING_KEY", TestKeys.Jwt);
        builder.UseSetting("SENDIFY_TELEGRAM_BOT_TOKEN", TestKeys.TelegramBot);
        builder.UseSetting("SENDIFY_TELEGRAM_INITDATA_MAX_AGE_SECONDS", "86400");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(Otp);
            services.RemoveAll<IClock>();
            services.AddSingleton<IClock>(Clock);
        });
    }
}
