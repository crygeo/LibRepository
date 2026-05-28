using System.Globalization;
using System.Xml.Linq;

namespace LibAlbionData.Clusters;

/// <summary>
/// Parsea craftingmodifiers.bin y construye los índices de búsqueda.
/// El resultado es un <see cref="AlbionCraftingModifiersData"/> que resuelve
/// las bonificaciones de un cluster en O(1).
/// </summary>
public sealed class AlbionCraftingModifiersLoader
{
    public AlbionCraftingModifiersData LoadFromDocument(XDocument document)
    {
        var byClusterId = new Dictionary<string, CraftingLocation>(StringComparer.OrdinalIgnoreCase);
        var byGroup     = new Dictionary<(string Continent, string Biome, string Quality), CraftingLocation>();

        foreach (var element in document.Descendants("craftinglocation"))
        {
            var location = ParseLocation(element);

            var clusterId = AttributeValue(element, "clusterid");
            if (clusterId is not null)
            {
                byClusterId[clusterId] = location;
                continue;
            }

            var continent = AttributeValue(element, "continent");
            var biome     = AttributeValue(element, "biome");
            var quality   = AttributeValue(element, "clusterquality");

            if (continent is not null && biome is not null && quality is not null)
            {
                var key = (
                    continent.ToUpperInvariant(),
                    biome.ToUpperInvariant(),
                    quality.ToUpperInvariant()
                );
                byGroup[key] = location;
            }
        }

        return new AlbionCraftingModifiersData(byClusterId, byGroup);
    }

    private static CraftingLocation ParseLocation(XElement element)
    {
        var refiningBonus = ParseDecimal(AttributeValue(element.Element("refiningbonus"), "value")) ?? 0m;
        var craftingBonus = ParseDecimal(AttributeValue(element.Element("craftingbonus"),  "value")) ?? 0m;

        var modifiers = element
            .Elements("craftingmodifier")
            .Select(m => new CraftingModifierBonus
            {
                Name  = AttributeValue(m, "name") ?? string.Empty,
                Value = ParseDecimal(AttributeValue(m, "value")) ?? 0m
            })
            .ToList();

        return new CraftingLocation
        {
            RefiningBonus = refiningBonus,
            CraftingBonus = craftingBonus,
            Modifiers     = modifiers
        };
    }

    private static string? AttributeValue(XElement? element, string name)
        => (string?)element?.Attribute(name);

    private static decimal? ParseDecimal(string? value)
        => decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
}
