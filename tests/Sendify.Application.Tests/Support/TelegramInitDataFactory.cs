using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Sendify.Application.Tests.Support;

internal static class TelegramInitDataFactory
{
    public const string BotToken = "123456:TEST-TELEGRAM-BOT-TOKEN";

    public static string Create(
        long telegramUserId,
        DateTimeOffset authDate,
        string botToken = BotToken,
        string? hashOverride = null)
    {
        var userJson = JsonSerializer.Serialize(new { id = telegramUserId, first_name = "Nigar" });

        var fields = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["auth_date"] = authDate.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ["query_id"] = "AAEtest",
            ["user"] = userJson,
        };
        var hash = hashOverride ?? Sign(fields, botToken);
        return "auth_date=" + Uri.EscapeDataString(fields["auth_date"])
            + "&query_id=" + Uri.EscapeDataString(fields["query_id"])
            + "&user=" + Uri.EscapeDataString(fields["user"])
            + "&hash=" + Uri.EscapeDataString(hash);
    }

    public static string Sign(IReadOnlyDictionary<string, string> fields, string botToken)
    {
        var dataCheck = string.Join(
            '\n',
            fields
                .Where(pair => pair.Key != "hash")
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key + "=" + pair.Value));
        var secret = HMACSHA256.HashData(Encoding.UTF8.GetBytes("WebAppData"), Encoding.UTF8.GetBytes(botToken));
        var hash = HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(dataCheck));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
