using Sendify.Domain.Entities;

namespace Sendify.Domain.Cities;

public static class CityAliasSeed
{
    public static IReadOnlyList<CityAlias> All { get; } =
    [
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000001"), "Bakı", "Baku"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000002"), "Bakı", "Баку"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000003"), "Gəncə", "Ganja"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000004"), "Gəncə", "Gence"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000005"), "Sumqayıt", "Sumgait"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000006"), "Lənkəran", "Lankaran"),
        CityAlias.Create(Guid.Parse("6f1c0a1e-1f4a-4a1e-9a1e-000000000007"), "Naxçıvan", "Nakhchivan"),
    ];
}
