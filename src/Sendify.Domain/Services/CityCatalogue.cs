using Sendify.Domain.Cities;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Services;

public sealed class CityCatalogue
{
    private readonly Dictionary<string, string> _canonicalByName;

    private CityCatalogue(Dictionary<string, string> canonicalByName) => _canonicalByName = canonicalByName;

    public static CityCatalogue Empty { get; } = new(new Dictionary<string, string>(StringComparer.Ordinal));

    public static CityCatalogue FromSeed() => FromAliases(CityAliasSeed.All);

    public static CityCatalogue FromAliases(IEnumerable<CityAlias> aliases)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var alias in aliases)
        {
            Add(map, alias.Alias, alias.Canonical);
            Add(map, alias.Canonical, alias.Canonical);

            // ASCII uppercase I lowercases to dotless ı under az-AZ, so "SUMGAIT" is stored as "Sumgaıt"
            // while the seeded English alias is "Sumgait". Index that dotless form too.
            var dotless = alias.Alias.Replace('i', 'ı').Replace('İ', 'I');
            if (!string.Equals(dotless, alias.Alias, StringComparison.Ordinal))
            {
                Add(map, dotless, alias.Canonical);
            }
        }

        return new CityCatalogue(map);
    }

    private static void Add(Dictionary<string, string> map, string key, string canonical)
    {
        if (map.TryGetValue(key, out var existing)
            && !string.Equals(existing, canonical, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(ErrorCodes.CityAliasConflict);
        }

        map[key] = canonical;
    }

    public string Resolve(CityName city) =>
        _canonicalByName.TryGetValue(city.Value, out var canonical) ? canonical : city.Value;

    public Result<string> Resolve(string? input)
    {
        var name = CityName.Create(input);
        if (name.IsFailure)
        {
            return Result<string>.Fail(name.Errors);
        }

        return Result<string>.Ok(Resolve(name.Value));
    }
}
