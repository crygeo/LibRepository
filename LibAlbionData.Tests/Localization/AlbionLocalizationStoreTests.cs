using System.Xml.Linq;
using LibAlbionData.Localization;

namespace LibAlbionData.Tests.Localization;

public sealed class AlbionLocalizationStoreTests
{
    [Fact]
    public void ResolveItemName_UsesRequestedLanguage()
    {
        var store = AlbionLocalizationStore.FromDocument(XDocument.Parse("""
            <tmx>
              <body>
                <tu tuid="@ITEMS_T7_MAIN_SPEAR">
                  <tuv xml:lang="EN-US"><seg>Adept's Spear</seg></tuv>
                  <tuv xml:lang="ES-ES"><seg>Lanza del adepto</seg></tuv>
                </tu>
              </body>
            </tmx>
            """));

        var result = store.ResolveItemName("@ITEMS_T7_MAIN_SPEAR", "ES-ES", "EN-US");

        Assert.Equal("Lanza del adepto", result);
    }

    [Fact]
    public void ResolveItemName_FallsBackToDefaultLanguage()
    {
        var store = AlbionLocalizationStore.FromDocument(XDocument.Parse("""
            <tmx>
              <body>
                <tu tuid="@ITEMS_T7_MAIN_SPEAR">
                  <tuv xml:lang="EN-US"><seg>Adept's Spear</seg></tuv>
                </tu>
              </body>
            </tmx>
            """));

        var result = store.ResolveItemName("@ITEMS_T7_MAIN_SPEAR", "ES-ES", "EN-US");

        Assert.Equal("Adept's Spear", result);
    }

    [Fact]
    public void ResolveItemDescription_ReturnsKeyWhenMissing()
    {
        var store = AlbionLocalizationStore.Empty;

        var result = store.ResolveItemDescription("@ITEMS_UNKNOWN_DESC", "ES-ES", "EN-US");

        Assert.Equal("@ITEMS_UNKNOWN_DESC", result);
    }
}
