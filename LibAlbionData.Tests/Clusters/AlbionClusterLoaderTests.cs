using System.Xml.Linq;
using LibAlbionData.Clusters;

namespace LibAlbionData.Tests.Clusters;

public sealed class AlbionClusterLoaderTests
{
    // ── Ciudad DEFAULT ────────────────────────────────────────────────────────

    [Fact]
    public void LoadFromDocument_CityCluster_HasNoBiomeOrContinent()
    {
        var cluster = LoadFixture().Single(c => c.ClusterId == "1000");

        Assert.Equal("Lymhurst",  cluster.DisplayName);
        Assert.Equal("DEFAULT",   cluster.RareResourceDistribution);
        Assert.Null(cluster.Biome);
        Assert.Null(cluster.Continent);
        Assert.Null(cluster.ClusterQuality);
    }

    // ── Outlands por biome ────────────────────────────────────────────────────

    [Theory]
    [InlineData("1359", "1359_WRL_FR_AUTO_T8_MOR_OUT_Q5.cluster.xml", "OUT_Q5", "FOREST",   "OUTLANDS", "Q5")]
    [InlineData("0313", "0313_WRL_SW_AUTO_T5_KPR_OUT_Q5.cluster.xml", "OUT_Q5", "SWAMP",    "OUTLANDS", "Q5")]
    [InlineData("2305", "2305_WRL_ST_AUTO_T5_KPR_OUT_Q1.cluster.xml", "OUT_Q1", "STEPPE",   "OUTLANDS", "Q1")]
    [InlineData("4308", "4308_WRL_MN_AUTO_T5_KPR_OUT_Q1.cluster.xml", "OUT_Q1", "MOUNTAIN", "OUTLANDS", "Q1")]
    [InlineData("3338", "3338_WRL_HL_AUTO_T7_UND_OUT_Q3.cluster.xml", "OUT_Q3", "HIGHLAND", "OUTLANDS", "Q3")]
    public void LoadFromDocument_OutlandsCluster_ExtractsBiomeFromFilename(
        string id, string file, string dist, string expectedBiome, string expectedContinent, string expectedQuality)
    {
        var document = XDocument.Parse($"""
            <world>
              <cluster id="{id}" file="{file}" displayname="Test Zone"
                       rareresourcedistribution="{dist}" />
            </world>
            """);

        var loader  = new AlbionClusterLoader();
        var cluster = loader.LoadFromDocument(document).Single();

        Assert.Equal(expectedBiome,     cluster.Biome);
        Assert.Equal(expectedContinent, cluster.Continent);
        Assert.Equal(expectedQuality,   cluster.ClusterQuality);
    }

    // ── Zonas sin bonificaciones ──────────────────────────────────────────────

    [Theory]
    [InlineData("RED")]
    [InlineData("YELLOW")]
    [InlineData("SAFE")]
    [InlineData("ROADS")]
    public void LoadFromDocument_NonOutlandsZone_HasNoBiomeOrContinent(string dist)
    {
        var document = XDocument.Parse($"""
            <world>
              <cluster id="9999" file="9999_WRL_FR_AUTO_T5_KPR_ROY.cluster.xml"
                       displayname="Test Zone" rareresourcedistribution="{dist}" />
            </world>
            """);

        var loader  = new AlbionClusterLoader();
        var cluster = loader.LoadFromDocument(document).Single();

        Assert.Null(cluster.Biome);
        Assert.Null(cluster.Continent);
        Assert.Null(cluster.ClusterQuality);
    }

    // ── Múltiples clusters ────────────────────────────────────────────────────

    [Fact]
    public void LoadFromDocument_ParsesAllClusters()
    {
        var clusters = LoadFixture();

        Assert.Equal(3, clusters.Count);
    }

    // ── Fixture ───────────────────────────────────────────────────────────────

    private static IReadOnlyList<AlbionCluster> LoadFixture()
    {
        var document = XDocument.Parse("""
            <world>
              <cluster id="1000" file="1000_CTY_FR_AUTO_T1_NON.cluster.xml"
                       displayname="Lymhurst" rareresourcedistribution="DEFAULT" />
              <cluster id="1359" file="1359_WRL_FR_AUTO_T8_MOR_OUT_Q5.cluster.xml"
                       displayname="Rivercopse Fount" rareresourcedistribution="OUT_Q5" />
              <cluster id="5001" file="5001_WRL_SW_AUTO_T6_MOR_OUT_Q3.cluster.xml"
                       displayname="Mudwater Crossing" rareresourcedistribution="OUT_Q3" />
            </world>
            """);

        return new AlbionClusterLoader().LoadFromDocument(document);
    }
}
