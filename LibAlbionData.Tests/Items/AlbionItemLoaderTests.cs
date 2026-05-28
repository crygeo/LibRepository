using System.Xml.Linq;
using LibAlbionData.Items;
using LibAlbionData.Localization;

namespace LibAlbionData.Tests.Items;

public sealed class AlbionItemLoaderTests
{
    [Fact]
    public void LoadFromDocument_CreatesBaseAndEnchantedItems()
    {
        var items = LoadFixture();

        Assert.Contains(items, x => x.ItemId == "T7_MAIN_SPEAR" && x.EnchantmentLevel == 0);
        Assert.Contains(items, x => x.ItemId == "T7_MAIN_SPEAR@1" && x.EnchantmentLevel == 1);
        Assert.Contains(items, x => x.ItemId == "T7_MAIN_SPEAR@2" && x.EnchantmentLevel == 2);
    }

    [Fact]
    public void LoadFromDocument_PreservesCategoriesAndRawAttributes()
    {
        var item = LoadFixture().Single(x => x.ItemId == "T7_MAIN_SPEAR");

        Assert.Equal("weapon", item.NodeType);
        Assert.Equal("weapons", item.ShopCategory);
        Assert.Equal("spear", item.ShopSubCategory1);
        Assert.Equal("spear_main_spear", item.ShopSubCategory2);
        Assert.Equal("spear", item.CraftingCategory);
        Assert.Equal("41", item.RawAttributes["attackdamage"]);
    }

    [Fact]
    public void LoadFromDocument_ParsesBaseCraftingRecipe()
    {
        var item = LoadFixture().Single(x => x.ItemId == "T7_MAIN_SPEAR");

        Assert.NotNull(item.CraftingRecipe);
        Assert.Equal(6893, item.CraftingRecipe.CraftingFocus);
        Assert.Equal(2.5m, item.CraftingRecipe.Time);
        Assert.Equal(0m, item.CraftingRecipe.Silver);
        Assert.Collection(item.CraftingRecipe.Ingredients,
            ingredient =>
            {
                Assert.Equal("T7_PLANKS", ingredient.Item.ItemId);
                Assert.Equal(16m, ingredient.Count);
                Assert.Null(ingredient.EnchantmentLevel);
            },
            ingredient =>
            {
                Assert.Equal("T7_METALBAR", ingredient.Item.ItemId);
                Assert.Equal(8m, ingredient.Count);
                Assert.Null(ingredient.EnchantmentLevel);
            });
    }

    [Fact]
    public void LoadFromDocument_ParsesEnchantedCraftingRecipe()
    {
        var item = LoadFixture().Single(x => x.ItemId == "T7_MAIN_SPEAR@1");

        Assert.NotNull(item.CraftingRecipe);
        Assert.Equal(12064, item.CraftingRecipe.CraftingFocus);
        Assert.Equal(3.75m, item.CraftingRecipe.Time);
        Assert.Collection(item.CraftingRecipe.Ingredients,
            ingredient =>
            {
                Assert.Equal("T7_PLANKS_LEVEL1", ingredient.Item.ItemId);
                Assert.Equal(16m, ingredient.Count);
                Assert.Equal(1, ingredient.EnchantmentLevel);
            },
            ingredient =>
            {
                Assert.Equal("T7_METALBAR_LEVEL1", ingredient.Item.ItemId);
                Assert.Equal(8m, ingredient.Count);
                Assert.Equal(1, ingredient.EnchantmentLevel);
            });
    }

    [Fact]
    public void LoadFromDocument_ParsesUpgradeRecipeWithSourceAndTarget()
    {
        var item = LoadFixture().Single(x => x.ItemId == "T7_MAIN_SPEAR@2");

        Assert.NotNull(item.UpgradeRecipe);
        Assert.Equal("T7_MAIN_SPEAR@1", item.UpgradeRecipe.SourceItem.ItemId);
        Assert.Equal("T7_MAIN_SPEAR@2", item.UpgradeRecipe.TargetItem.ItemId);
        Assert.Single(item.UpgradeRecipe.Ingredients);
        Assert.Equal("T7_SOUL", item.UpgradeRecipe.Ingredients[0].Item.ItemId);
        Assert.Equal(288m, item.UpgradeRecipe.Ingredients[0].Count);
    }

    [Fact]
    public void LoadFromDocument_PreservesSpellReference()
    {
        var item = LoadFixture().Single(x => x.ItemId == "T7_MAIN_SPEAR");

        Assert.Equal("T4_MAIN_SPEAR", item.SpellListReference);
        Assert.Empty(item.SpellUniqueNames);
    }

    private static IReadOnlyList<LibAlbionData.Models.AlbionItem> LoadFixture()
    {
        var document = XDocument.Parse("""
            <items>
              <simpleitem uniquename="T7_PLANKS" />
              <simpleitem uniquename="T7_METALBAR" />
              <simpleitem uniquename="T7_PLANKS_LEVEL1" />
              <simpleitem uniquename="T7_METALBAR_LEVEL1" />
              <simpleitem uniquename="T7_PLANKS_LEVEL2" />
              <simpleitem uniquename="T7_METALBAR_LEVEL2" />
              <simpleitem uniquename="T7_RUNE" />
              <simpleitem uniquename="T7_SOUL" />
              <weapon uniquename="T7_MAIN_SPEAR" shopcategory="weapons" shopsubcategory1="spear" shopsubcategory2="spear_main_spear" craftingcategory="spear" slottype="mainhand" tier="7" attackdamage="41">
                <craftingrequirements silver="0" time="2.5" craftingfocus="6893">
                  <craftresource uniquename="T7_PLANKS" count="16" />
                  <craftresource uniquename="T7_METALBAR" count="8" />
                </craftingrequirements>
                <craftingspelllist reference="T4_MAIN_SPEAR" />
                <enchantments>
                  <enchantment enchantmentlevel="1" itempower="1100">
                    <craftingrequirements silver="0" time="3.75" craftingfocus="12064">
                      <craftresource uniquename="T7_PLANKS_LEVEL1" enchantmentlevel="1" count="16" />
                      <craftresource uniquename="T7_METALBAR_LEVEL1" enchantmentlevel="1" count="8" />
                    </craftingrequirements>
                    <upgraderequirements>
                      <upgraderesource uniquename="T7_RUNE" count="288" />
                    </upgraderequirements>
                  </enchantment>
                  <enchantment enchantmentlevel="2" itempower="1200">
                    <craftingrequirements silver="0" time="4.5" craftingfocus="21111">
                      <craftresource uniquename="T7_PLANKS_LEVEL2" enchantmentlevel="2" count="16" />
                      <craftresource uniquename="T7_METALBAR_LEVEL2" enchantmentlevel="2" count="8" />
                    </craftingrequirements>
                    <upgraderequirements>
                      <upgraderesource uniquename="T7_SOUL" count="288" />
                    </upgraderequirements>
                  </enchantment>
                </enchantments>
              </weapon>
            </items>
            """);

        var loader = new AlbionItemLoader(AlbionLocalizationStore.Empty, "ES-ES", "EN-US");
        return loader.LoadFromDocument(document);
    }
}
