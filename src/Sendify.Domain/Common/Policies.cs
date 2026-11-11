namespace Sendify.Domain.Common;

public static class OtpPolicy
{
    public const int CodeLength = 6;
    public const int MaxAttempts = 3;
    public const int MaxSendsPerWindow = 3;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan SendWindow = TimeSpan.FromHours(1);
}

public static class AuthPolicy
{
    public static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(30);
}

public static class Currencies
{
    public const string Azn = "AZN";
    public const string Usd = "USD";
    public const string Eur = "EUR";
    public const string Rub = "RUB";

    public static readonly IReadOnlySet<string> Supported = new HashSet<string>(StringComparer.Ordinal)
    {
        Azn,
        Usd,
        Eur,
        Rub,
    };
}

public static class Locales
{
    public const string English = "en";
}

public static class TimeZones
{
    public const string AsiaBaku = "Asia/Baku";
}
