using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using Sendify.Application.Common;
using Sendify.Application.Localization;
using Sendify.Domain.Common;

namespace Sendify.Application.Telegram;

public sealed record TelegramAuthSettings(string? BotToken, TimeSpan InitDataMaxAge)
{
    public static readonly TimeSpan DefaultInitDataMaxAge = TimeSpan.FromHours(24);

    public static readonly TimeSpan FutureSkew = TimeSpan.FromSeconds(60);
}

public sealed record VerifiedTelegramUser(long TelegramUserId, DateTimeOffset AuthDate);

public interface ITelegramInitDataVerifier
{
    AppResult<VerifiedTelegramUser> Verify(string? initData);
}

public sealed class TelegramInitDataVerifier : ITelegramInitDataVerifier
{
    private readonly IClock _clock;
    private readonly TelegramAuthSettings _settings;
    private readonly IErrorText _text;

    public TelegramInitDataVerifier(IClock clock, TelegramAuthSettings settings, IErrorText text)
    {
        _clock = clock;
        _settings = settings;
        _text = text;
    }

    public AppResult<VerifiedTelegramUser> Verify(string? initData)
    {
        if (string.IsNullOrWhiteSpace(_settings.BotToken))
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramNotConfigured, _text);
        }

        if (string.IsNullOrWhiteSpace(initData))
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataRequired, _text);
        }

        if (!TryParse(initData, out var fields) || !fields.TryGetValue("hash", out var hash) || string.IsNullOrWhiteSpace(hash))
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataMalformed, _text);
        }

        if (!fields.TryGetValue("auth_date", out var authDateRaw)
            || !long.TryParse(authDateRaw, NumberStyles.None, CultureInfo.InvariantCulture, out var authDateUnix)
            || !fields.TryGetValue("user", out var userJson)
            || string.IsNullOrWhiteSpace(userJson)
            || !TryReadUserId(userJson, out var telegramUserId))
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataMalformed, _text);
        }

        if (!HashMatches(fields, hash, _settings.BotToken))
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataInvalid, _text);
        }

        DateTimeOffset authDate;
        try
        {
            authDate = DateTimeOffset.FromUnixTimeSeconds(authDateUnix);
        }
        catch (ArgumentOutOfRangeException)
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataMalformed, _text);
        }

        var now = _clock.UtcNow;
        if (authDate - now > TelegramAuthSettings.FutureSkew)
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataInvalid, _text);
        }

        if (now - authDate > _settings.InitDataMaxAge)
        {
            return ApplicationErrors.Fail<VerifiedTelegramUser>(ErrorCodes.TelegramInitDataExpired, _text);
        }

        return AppResult<VerifiedTelegramUser>.Ok(new VerifiedTelegramUser(telegramUserId, authDate));
    }

    internal static string Sign(IReadOnlyDictionary<string, string> fields, string botToken)
    {
        var dataCheck = DataCheckString(fields);
        var secret = HmacSha256(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(botToken));
        var hash = HmacSha256(secret, Encoding.UTF8.GetBytes(dataCheck));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool HashMatches(IReadOnlyDictionary<string, string> fields, string presentedHash, string botToken)
    {
        byte[] presented;
        try
        {
            presented = Convert.FromHexString(presentedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        var expectedHex = Sign(fields, botToken);
        var expected = Convert.FromHexString(expectedHex);
        return presented.Length == expected.Length && CryptographicOperations.FixedTimeEquals(presented, expected);
    }

    private static string DataCheckString(IReadOnlyDictionary<string, string> fields) =>
        string.Join(
            '\n',
            fields
                .Where(pair => !string.Equals(pair.Key, "hash", StringComparison.Ordinal))
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key + "=" + pair.Value));

    private static byte[] HmacSha256(byte[] key, byte[] message)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(message);
    }

    private static bool TryReadUserId(string userJson, out long telegramUserId)
    {
        telegramUserId = 0;
        try
        {
            using var document = JsonDocument.Parse(userJson);
            if (!document.RootElement.TryGetProperty("id", out var idElement))
            {
                return false;
            }

            if (idElement.ValueKind == JsonValueKind.Number && idElement.TryGetInt64(out telegramUserId))
            {
                return telegramUserId > 0;
            }

            return idElement.ValueKind == JsonValueKind.String
                && long.TryParse(idElement.GetString(), NumberStyles.None, CultureInfo.InvariantCulture, out telegramUserId)
                && telegramUserId > 0;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static bool TryParse(string initData, out Dictionary<string, string> fields)
    {
        fields = new Dictionary<string, string>(StringComparer.Ordinal);
        var query = initData[0] == '?' ? initData[1..] : initData;
        if (query.Length == 0)
        {
            return false;
        }

        foreach (var part in query.Split('&', StringSplitOptions.None))
        {
            if (part.Length == 0)
            {
                return false;
            }

            var separator = part.IndexOf('=');
            if (separator <= 0)
            {
                return false;
            }

            string key;
            string value;
            try
            {
                key = Uri.UnescapeDataString(part[..separator].Replace('+', ' '));
                value = Uri.UnescapeDataString(part[(separator + 1)..].Replace('+', ' '));
            }
            catch (UriFormatException)
            {
                return false;
            }

            if (key.Length == 0 || !fields.TryAdd(key, value))
            {
                return false;
            }
        }

        return fields.Count > 0;
    }
}
