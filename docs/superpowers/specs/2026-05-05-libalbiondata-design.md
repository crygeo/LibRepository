# LibAlbionData Design

## Context

`LibAlbionData` is a reusable .NET library for loading Albion Online game data from a local game installation. It should not depend on a fixed installation path because users may install Albion Online in different directories or drives.

The first supported dataset is `items.bin`, including all items, base crafting recipes, enchanted crafting recipes, upgrade recipes, categories, localization, and raw XML attributes.

## Goals

- Provide a simple public facade through `AlbionData`.
- Allow explicit path and language configuration.
- Resolve the Albion Online path automatically when no path is provided.
- Load all valid items, not only craftable items, because recipes can reference non-craftable resources.
- Preserve raw XML attributes for future projects.
- Parse base and enchanted crafting recipes.
- Parse upgrade requirements as transformations from the previous enchantment to the target enchantment.
- Keep spell loading out of scope for the first version.

## Public API

`AlbionData` is the main entry point.

```csharp
var albion = new AlbionData(path: savedPath, lang: savedLang);

albion.SetPath(newPath);
albion.SetLang("ES-ES");

var items = await albion.LoadItemsAsync();
var maps = await albion.LoadMapsAsync();
```

Constructor behavior:

- If `path` is provided, validate it before loading data.
- If `path` is null, use `AlbionGamePathResolver` to discover the installation.
- If no path can be resolved, throw a clear exception when loading data.
- Default language is `ES-ES`.
- Fallback language is `EN-US`.

Mutation behavior:

- `SetPath(string path)` updates the game path and clears all cached data.
- `SetLang(string lang)` updates the active language and clears cached data that depends on localization.

## Components

`AlbionData`

- Public facade.
- Stores current path, language, and fallback language.
- Exposes domain loaders such as `LoadItemsAsync()` and future `LoadMapsAsync()`.

`AlbionGamePathResolver`

- Tries to find the Albion Online game folder.
- Validates that `Albion-Online.exe` exists.
- Validates that `Albion-Online_Data/StreamingAssets/GameData/items.bin` exists.
- Uses common install locations first.
- May later support registry, shortcuts, or optional broader disk search.

`AlbionGameFileReader`

- Reads encrypted `.bin` files.
- Decrypts and decompresses them.
- Returns XML content or an XML document.

`AlbionLocalizationStore`

- Loads `localization.bin`.
- Resolves item names and descriptions by language.
- Falls back from configured language to `EN-US`.
- Keeps raw localization keys when no text is found.

`AlbionItemLoader`

- Parses `items.bin`.
- Creates items for base entries and enchantment variants.
- Parses recipes, ingredients, upgrade requirements, categories, craft spell references, and raw attributes.

## Item Model

Each base item and enchanted item variant is represented as a separate `AlbionItem`.

For example, `T7_MAIN_SPEAR` creates:

- `T7_MAIN_SPEAR` with `EnchantmentLevel = 0`
- `T7_MAIN_SPEAR@1` with `EnchantmentLevel = 1`
- `T7_MAIN_SPEAR@2` with `EnchantmentLevel = 2`
- `T7_MAIN_SPEAR@3` with `EnchantmentLevel = 3`
- `T7_MAIN_SPEAR@4` with `EnchantmentLevel = 4`

`BaseUniqueName` preserves the XML `uniquename`. `ItemId` is the stable library key:

```csharp
ItemId = EnchantmentLevel == 0
    ? BaseUniqueName
    : $"{BaseUniqueName}@{EnchantmentLevel}";
```

Suggested model:

```csharp
public sealed record AlbionItem
{
    public required string ItemId { get; init; }
    public required string BaseUniqueName { get; init; }
    public required string NodeType { get; init; }
    public string? Name { get; init; }
    public string? Description { get; init; }
    public int? Tier { get; init; }
    public int EnchantmentLevel { get; init; }
    public string? SlotType { get; init; }
    public string? ShopCategory { get; init; }
    public string? ShopSubCategory1 { get; init; }
    public string? ShopSubCategory2 { get; init; }
    public string? CraftingCategory { get; init; }
    public IReadOnlyList<string> SpellUniqueNames { get; init; } = [];
    public string? SpellListReference { get; init; }
    public AlbionCraftingRecipe? CraftingRecipe { get; init; }
    public AlbionUpgradeRecipe? UpgradeRecipe { get; init; }
    public IReadOnlyDictionary<string, string> RawAttributes { get; init; }
        = new Dictionary<string, string>();
}
```

## Crafting Recipes

`craftingrequirements` is a full crafting recipe. `craftresource` is an ingredient.

Base recipe example:

```xml
<craftingrequirements silver="0" time="2.5" craftingfocus="6893">
  <craftresource uniquename="T7_PLANKS" count="16" />
  <craftresource uniquename="T7_METALBAR" count="8" />
</craftingrequirements>
```

Enchanted recipe example:

```xml
<craftingrequirements silver="0" time="3.75" craftingfocus="12064">
  <craftresource uniquename="T7_PLANKS_LEVEL1" enchantmentlevel="1" count="16" />
  <craftresource uniquename="T7_METALBAR_LEVEL1" enchantmentlevel="1" count="8" />
</craftingrequirements>
```

Suggested model:

```csharp
public sealed record AlbionCraftingRecipe
{
    public IReadOnlyList<AlbionCraftingIngredient> Ingredients { get; init; } = [];
    public int? CraftingFocus { get; init; }
    public decimal? Time { get; init; }
    public decimal? Silver { get; init; }
    public int? AmountCrafted { get; init; }
    public IReadOnlyDictionary<string, string> RawAttributes { get; init; }
        = new Dictionary<string, string>();
}

public sealed record AlbionCraftingIngredient
{
    public required AlbionItem Item { get; init; }
    public decimal Count { get; init; }
    public int? EnchantmentLevel { get; init; }
    public IReadOnlyDictionary<string, string> RawAttributes { get; init; }
        = new Dictionary<string, string>();
}
```

Implementation note: parse ingredients first by XML `uniquename`, then resolve them to `AlbionItem` after all base and enchanted items have been indexed.

## Upgrade Recipes

`upgraderequirements` is not a crafting recipe from zero. It represents upgrading the previous enchantment variant into the target variant.

Example:

- To get `T7_MAIN_SPEAR@1`, use source item `T7_MAIN_SPEAR` plus `288` `T7_RUNE`.
- To get `T7_MAIN_SPEAR@2`, use source item `T7_MAIN_SPEAR@1` plus `288` `T7_SOUL`.

Suggested model:

```csharp
public sealed record AlbionUpgradeRecipe
{
    public required AlbionItem SourceItem { get; init; }
    public required AlbionItem TargetItem { get; init; }
    public IReadOnlyList<AlbionCraftingIngredient> Ingredients { get; init; } = [];
    public IReadOnlyDictionary<string, string> RawAttributes { get; init; }
        = new Dictionary<string, string>();
}
```

## Categories And Spell References

The item loader should expose category attributes to support searches similar to the in-game market:

- `shopcategory`
- `shopsubcategory1`
- `shopsubcategory2`
- `craftingcategory`
- `slottype`
- XML node type, such as `weapon`, `equipmentitem`, `mount`, or `simpleitem`

`craftingspelllist` refers to item spells. The first version will not load `spells.bin`. It will only preserve spell references as `SpellUniqueNames`.

If `craftingspelllist` uses `reference="T4_MAIN_SPEAR"`, the loader should preserve that value in `SpellListReference`. It does not need to resolve inherited spell lists in the first version.

## Error Handling

- Missing game path: throw a clear `AlbionGamePathNotFoundException`.
- Invalid game path: throw a clear `AlbionGamePathInvalidException`.
- Missing required game data file: throw an exception naming the missing file.
- Missing localization entry: keep the localization key instead of failing.
- Missing ingredient target item: keep enough raw data to diagnose the issue. The first implementation should prefer not to silently drop the ingredient.

## Testing Strategy

- Unit test path validation and resolver fallback behavior.
- Unit test recipe parsing using small XML fixtures.
- Unit test enchanted item variant creation.
- Unit test upgrade source and target calculation.
- Unit test localization fallback.
- Build the library after implementation.

## Out Of Scope For First Version

- Loading `spells.bin` into `AlbionSpell`.
- Resolving inherited `craftingspelllist` references.
- Loading maps.
- Loading item images.
- Broad full-disk search for Albion installation.
