using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public readonly record struct WeightKg
{
    private WeightKg(decimal value) => Value = value;

    public decimal Value { get; }

    public static Result<WeightKg> Create(decimal? kilograms, string requiredCode, string invalidCode)
    {
        if (kilograms is null)
        {
            return Result<WeightKg>.Fail(requiredCode);
        }

        if (kilograms.Value <= 0 || !DecimalRules.HasAtMostTwoDecimalPlaces(kilograms.Value))
        {
            return Result<WeightKg>.Fail(invalidCode);
        }

        return Result<WeightKg>.Ok(new WeightKg(kilograms.Value));
    }

    public static WeightKg FromPersisted(decimal value) => new(value);
}
