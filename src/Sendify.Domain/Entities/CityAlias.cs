using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Entities;

public sealed class CityAlias
{
    private CityAlias()
    {
        Canonical = string.Empty;
        Alias = string.Empty;
    }

    private CityAlias(Guid id, string canonical, string alias)
    {
        Id = id;
        Canonical = canonical;
        Alias = alias;
    }

    public Guid Id { get; private set; }

    public string Canonical { get; private set; }

    public string Alias { get; private set; }

    public static CityAlias Create(Guid id, string canonical, string alias)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(ErrorCodes.CityRequired, nameof(id));
        }

        var canonicalName = CityName.Create(canonical);
        var aliasName = CityName.Create(alias);
        if (canonicalName.IsFailure || aliasName.IsFailure)
        {
            throw new ArgumentException(ErrorCodes.CityRequired);
        }

        if (string.Equals(canonicalName.Value.Value, aliasName.Value.Value, StringComparison.Ordinal))
        {
            throw new ArgumentException(ErrorCodes.CityAliasIdentical);
        }

        return new CityAlias(id, canonicalName.Value.Value, aliasName.Value.Value);
    }
}
