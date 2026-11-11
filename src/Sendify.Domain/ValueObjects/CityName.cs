using Sendify.Domain.Common;
using Sendify.Domain.Services;

namespace Sendify.Domain.ValueObjects;

public sealed record CityName
{
    private CityName(string value, string searchKey)
    {
        Value = value;
        SearchKey = searchKey;
    }

    public string Value { get; }

    public string SearchKey { get; }

    public static Result<CityName> Create(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return Result<CityName>.Fail(ErrorCodes.CityRequired);
        }

        var normalised = CityNameNormalizer.Normalize(input);
        if (normalised.Length > FieldLimits.CityNameMaxLength)
        {
            return Result<CityName>.Fail(ErrorCodes.CityTooLong);
        }

        return Result<CityName>.Ok(new CityName(normalised, CityNameNormalizer.ToSearchKey(normalised)));
    }

    public static CityName FromPersisted(string value) =>
        new(value, CityNameNormalizer.ToSearchKey(value));
}
