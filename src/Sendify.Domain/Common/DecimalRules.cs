namespace Sendify.Domain.Common;

public static class DecimalRules
{
    public static bool HasAtMostTwoDecimalPlaces(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero) == value;
}
