using System.Xml.Linq;
using LibAlbionData.Clusters;

namespace LibAlbionData.Tests.Clusters;

public sealed class AlbionCraftingModifiersLoaderTests
{
    // ── Resolución por clusterid (ciudades) ───────────────────────────────────

    [Fact]
    public void GetModifiers_CityCluster_ResolvesByClusterId()
    {
        var data    = LoadFixture();
        var cluster = CityCluster("1000");

        var result = data.GetModifiers(cluster);

        Assert.NotNull(result);
        Assert.Equal(0.18m, result.RefiningBonus);
        Assert.Equal(0.18m, result.CraftingBonus);
    }

    [Fact]
    public void GetModifiers_CityCluster_ParsesModifiers()
    {
        var data   = LoadFixture();
        var result = data.GetModifiers(CityCluster("1000"))!;

        Assert.Contains(result.Modifiers, m => m.Name == "fiber"  && m.Value == 0.40m);
        Assert.Contains(result.Modifiers, m => m.Name == "sword"  && m.Value == 0.15m);
        Assert.Contains(result.Modifiers, m => m.Name == "bow"    && m.Value == 0.15m);
    }

    // ── Resolución por grupo (Outlands) ───────────────────────────────────────

    [Fact]
    public void GetModifiers_OutlandsCluster_ResolvesByGroup()
    {
        var data    = LoadFixture();
        var cluster = OutlandsCluster("OUTLANDS", "FOREST", "Q5");

        var result = data.GetModifiers(cluster);

        Assert.NotNull(result);
        Assert.Equal(0.30m, result.CraftingBonus);
    }

    [Fact]
    public void GetModifiers_OutlandsCluster_DifferentBiome_ResolvesCorrectGroup()
    {
        var data    = LoadFixture();
        var swamp   = data.GetModifiers(OutlandsCluster("OUTLANDS", "SWAMP", "Q5"));
        var forest  = data.GetModifiers(OutlandsCluster("OUTLANDS", "FOREST", "Q5"));

        Assert.NotNull(swamp);
        Assert.NotNull(forest);
        Assert.NotEqual(swamp!.CraftingBonus, forest!.CraftingBonus);
    }

    // ── Sin bonificaciones ────────────────────────────────────────────────────

    [Fact]
    public void GetModifiers_RedZoneCluster_ReturnsNull()
    {
        var data    = LoadFixture();
        var cluster = new AlbionCluster
        {
            ClusterId                = "9999",
            DisplayName              = "Red Zone",
            RareResourceDistribution = "RED"
            // Biome, Continent, ClusterQuality = null
        };

        var result = data.GetModifiers(cluster);

        Assert.Null(result);
    }

    [Fact]
    public void GetModifiers_UnknownClusterId_FallsBackToGroupOrNull()
    {
        var data    = LoadFixture();
        var cluster = new AlbionCluster
        {
            ClusterId                = "9999",
            DisplayName              = "Unknown",
            RareResourceDistribution = "OUT_Q5",
            Biome                    = "FOREST",
            Continent                = "OUTLANDS",
            ClusterQuality           = "Q5"
        };

        // Sin clusterid directo → resuelve por grupo
        var result = data.GetModifiers(cluster);

        Assert.NotNull(result);
    }

    // ── Fixture ───────────────────────────────────────────────────────────────

    private static AlbionCraftingModifiersData LoadFixture()
    {
        var document = XDocument.Parse("""
            <craftingmodifiers>

              <!-- Ciudad: id directo -->
              <craftinglocation clusterid="1000">
                <refiningbonus value="0.18" islandvalue="0"/>
                <craftingbonus value="0.18" islandvalue="0"/>
                <craftingmodifier name="fiber" value="0.40"/>
                <craftingmodifier name="sword" value="0.15"/>
                <craftingmodifier name="bow"   value="0.15"/>
              </craftinglocation>

              <!-- Outlands FOREST Q5 -->
              <craftinglocation continent="OUTLANDS" biome="FOREST" clusterquality="Q5">
                <refiningbonus value="0.25" islandvalue="0"/>
                <craftingbonus value="0.30" islandvalue="0"/>
                <craftingmodifier name="sword" value="0.20"/>
              </craftinglocation>

              <!-- Outlands SWAMP Q5 -->
              <craftinglocation continent="OUTLANDS" biome="SWAMP" clusterquality="Q5">
                <refiningbonus value="0.20" islandvalue="0"/>
                <craftingbonus value="0.22" islandvalue="0"/>
                <craftingmodifier name="leather_helmet" value="0.18"/>
              </craftinglocation>

            </craftingmodifiers>
            """);

        return new AlbionCraftingModifiersLoader().LoadFromDocument(document);
    }

    private static AlbionCluster CityCluster(string id) => new()
    {
        ClusterId                = id,
        DisplayName              = "City",
        RareResourceDistribution = "DEFAULT"
    };

    private static AlbionCluster OutlandsCluster(string continent, string biome, string quality) => new()
    {
        ClusterId                = "9000",
        DisplayName              = "Outlands Zone",
        RareResourceDistribution = $"OUT_{quality}",
        Continent                = continent,
        Biome                    = biome,
        ClusterQuality           = quality
    };
}
