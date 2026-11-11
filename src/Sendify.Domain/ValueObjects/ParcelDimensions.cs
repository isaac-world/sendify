using Sendify.Domain.Common;

namespace Sendify.Domain.ValueObjects;

public sealed record ParcelDimensions
{
    private ParcelDimensions()
    {
    }

    public decimal LengthCm { get; private set; }

    public decimal WidthCm { get; private set; }

    public decimal HeightCm { get; private set; }

    public static Result<ParcelDimensions> Create(decimal lengthCm, decimal widthCm, decimal heightCm)
    {
        if (!IsSide(lengthCm) || !IsSide(widthCm) || !IsSide(heightCm))
        {
            return Result<ParcelDimensions>.Fail(ErrorCodes.SendRequestDimensionsInvalid);
        }

        return Result<ParcelDimensions>.Ok(new ParcelDimensions
        {
            LengthCm = lengthCm,
            WidthCm = widthCm,
            HeightCm = heightCm,
        });
    }

    public static ParcelDimensions FromPersisted(decimal lengthCm, decimal widthCm, decimal heightCm) => new()
    {
        LengthCm = lengthCm,
        WidthCm = widthCm,
        HeightCm = heightCm,
    };

    private static bool IsSide(decimal value) => value > 0 && DecimalRules.HasAtMostTwoDecimalPlaces(value);
}
