using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public sealed record AskingPrice
{
    private AskingPrice()
    {
    }

    public decimal? Amount { get; private set; }

    public string? Currency { get; private set; }

    public bool IsNegotiable { get; private set; }

    public static AskingPrice Negotiable() => new() { IsNegotiable = true };

    public static Result<AskingPrice> Fixed(decimal amount, string? currency)
    {
        var errors = new List<string>();
        if (amount < 0 || !DecimalRules.HasAtMostTwoDecimalPlaces(amount))
        {
            errors.Add(ErrorCodes.TripPriceInvalid);
        }

        var normalised = currency?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalised) || !Currencies.Supported.Contains(normalised))
        {
            errors.Add(ErrorCodes.TripCurrencyUnsupported);
        }

        if (errors.Count > 0)
        {
            return Result<AskingPrice>.Fail([.. errors]);
        }

        return Result<AskingPrice>.Ok(new AskingPrice
        {
            Amount = amount,
            Currency = normalised,
            IsNegotiable = false,
        });
    }

    public static AskingPrice FromPersisted(decimal? amount, string? currency, bool isNegotiable) => new()
    {
        Amount = amount,
        Currency = currency,
        IsNegotiable = isNegotiable,
    };
}
