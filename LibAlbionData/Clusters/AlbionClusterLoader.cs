using System.Globalization;
using System.Xml.Linq;

namespace LibAlbionData.Clusters;

/// <summary>
/// Parsea world.bin (desencriptado como XDocument) y produce una lista de <see cref="AlbionCluster"/>.
///
/// Resolución de biome:
///   El biome no existe como atributo explícito en el XML; se extrae del nombre del archivo
///   del cluster (atributo <c>file</c>), cuyo tercer segmento contiene el código de biome:
///   FR → FOREST, SW → SWAMP, ST → STEPPE, MN → MOUNTAIN, HL → HIGHLAND.
///   Este parseo queda encapsulado aquí; el resto del sistema trabaja con el string "FOREST" etc.
/// </summary>
public sealed class AlbionClusterLoader
{
    private static readonly IReadOnlyDictionary<string, string> BiomeCodeMap =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["FR"] = "FOREST",
            ["SW"] = "SWAMP",
            ["ST"] = "STEPPE",
            ["MN"] = "MOUNTAIN",
            ["HL"] = "HIGHLAND"
        };

    public IReadOnlyList<AlbionCluster> LoadFromDocument(XDocument document)
    {
        var clusters = new List<AlbionCluster>();

        foreach (var element in document.Descendants("cluster"))
        {
            var id = AttributeValue(element, "id");
            if (string.IsNullOrWhiteSpace(id))
                continue;

            var displayName      = AttributeValue(element, "displayname")             ?? string.Empty;
            var rareResourceDist = AttributeValue(element, "rareresourcedistribution") ?? string.Empty;
            var file             = AttributeValue(element, "file")                     ?? string.Empty;
            var type             = AttributeValue(element, "type")                     ?? string.Empty;

            string? biome     = null;
            string? continent = null;
            string? quality   = null;

            if (rareResourceDist.StartsWith("OUT_", StringComparison.OrdinalIgnoreCase))
            {
                var distParts = rareResourceDist.Split('_');
                if (distParts.Length == 2)
                {
                    continent = "OUTLANDS";
                    quality   = distParts[1].ToUpperInvariant(); // Q1..Q6
                }

                // Extraer biome del tercer segmento del filename:
                // "1359_WRL_FR_AUTO_T8_MOR_OUT_Q5.cluster.xml" → segmento[2] = "FR"
                var fileParts = file.Split('_');
                if (fileParts.Length > 2)
                    BiomeCodeMap.TryGetValue(fileParts[2], out biome);
            }

            clusters.Add(new AlbionCluster
            {
                ClusterId                = id,
                DisplayName              = displayName,
                RareResourceDistribution = rareResourceDist,
                Type                     = type,
                Biome                    = biome,
                Continent                = continent,
                ClusterQuality           = quality
            });
        }

        return clusters;
    }

    private static string? AttributeValue(XElement element, string name)
        => (string?)element.Attribute(name);
}
