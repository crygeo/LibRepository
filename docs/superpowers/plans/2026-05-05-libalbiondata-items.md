# LibAlbionData Items Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the first usable `LibAlbionData` API for loading all Albion Online items from `items.bin`, including localization, base recipes, enchanted recipes, upgrade recipes, categories, spell references, and raw XML attributes.

**Architecture:** Add a public `AlbionData` facade that stores path and language state, delegates path discovery to `AlbionGamePathResolver`, delegates encrypted bin reading to `AlbionGameFileReader`, and delegates item parsing to `AlbionItemLoader`. Parse XML into intermediate ingredient references first, then resolve references to `AlbionItem` objects once every base and enchanted item variant exists.

**Tech Stack:** .NET 9, C# records, `System.Xml.Linq`, built-in DES/GZip APIs, xUnit test project.

---

## File Structure

- Create `LibAlbionData/AlbionData.cs`: public facade with constructor, `SetPath`, `SetLang`, and `LoadItemsAsync`.
- Create `LibAlbionData/Core/AlbionGamePathResolver.cs`: optional path discovery and validation.
- Create `LibAlbionData/Core/AlbionGameFileReader.cs`: DES decrypt and GZip decompress `.bin` files.
- Create `LibAlbionData/Core/AlbionGameDataPaths.cs`: central relative paths and validation helpers.
- Create `LibAlbionData/Core/Exceptions.cs`: clear library exceptions.
- Create `LibAlbionData/Localization/AlbionLocalizationStore.cs`: load `localization.bin` and resolve item text.
- Create `LibAlbionData/Models/AlbionItem.cs`: item model.
- Create `LibAlbionData/Models/AlbionCraftingRecipe.cs`: recipe and ingredient models.
- Create `LibAlbionData/Models/AlbionUpgradeRecipe.cs`: upgrade recipe model.
- Create `LibAlbionData/Items/AlbionItemLoader.cs`: parse item XML and resolve references.
- Keep `LibAlbionData/Items/ItemLoader.cs` until compatibility is discussed; do not use it in new code.
- Create `LibAlbionData.Tests/LibAlbionData.Tests.csproj`: xUnit tests.
- Create `LibAlbionData.Tests/Items/AlbionItemLoaderTests.cs`: XML fixture parser tests.
- Create `LibAlbionData.Tests/Core/AlbionGamePathResolverTests.cs`: path validation tests.
- Create `LibAlbionData.Tests/Localization/AlbionLocalizationStoreTests.cs`: localization fallback tests.

---

### Task 1: Add Test Project

**Files:**
- Create: `LibAlbionData.Tests/LibAlbionData.Tests.csproj`
- Modify: `LibSolutions.sln`

- [ ] **Step 1: Create the xUnit test project file**

Create `LibAlbionData.Tests/LibAlbionData.Tests.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.12.0" />
    <PackageReference Include="xunit" Version="2.9.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LibAlbionData\LibAlbionData.csproj" />
  </ItemGroup>
</Project>
```

- [ ] **Step 2: Add the test project to the solution**

Run:

```powershell
dotnet sln .\LibSolutions.sln add .\LibAlbionData.Tests\LibAlbionData.Tests.csproj
```

Expected: solution reports that `LibAlbionData.Tests` was added.

- [ ] **Step 3: Restore packages**

Run:

```powershell
dotnet restore .\LibSolutions.sln
```

Expected: restore succeeds for all projects.

- [ ] **Step 4: Commit**

```powershell
git add .\LibSolutions.sln .\LibAlbionData.Tests\LibAlbionData.Tests.csproj
git commit -m "test: add LibAlbionData test project"
```

---

### Task 2: Add Core Models

**Files:**
- Create: `LibAlbionData/Models/AlbionItem.cs`
- Create: `LibAlbionData/Models/AlbionCraftingRecipe.cs`
- Create: `LibAlbionData/Models/AlbionUpgradeRecipe.cs`

- [ ] **Step 1: Create item model**

Create `LibAlbionData/Models/AlbionItem.cs`:

```csharp
namespace LibAlbionData.Models;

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

- [ ] **Step 2: Create crafting recipe models**

Create `LibAlbionData/Models/AlbionCraftingRecipe.cs`:

```csharp
namespace LibAlbionData.Models;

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

- [ ] **Step 3: Create upgrade recipe model**

Create `LibAlbionData/Models/AlbionUpgradeRecipe.cs`:

```csharp
namespace LibAlbionData.Models;

public sealed record AlbionUpgradeRecipe
{
    public required AlbionItem SourceItem { get; init; }
    public required AlbionItem TargetItem { get; init; }
    public IReadOnlyList<AlbionCraftingIngredient> Ingredients { get; init; } = [];
    public IReadOnlyDictionary<string, string> RawAttributes { get; init; }
        = new Dictionary<string, string>();
}
```

- [ ] **Step 4: Build**

Run:

```powershell
dotnet build .\LibAlbionData\LibAlbionData.csproj
```

Expected: build succeeds.

- [ ] **Step 5: Commit**

```powershell
git add .\LibAlbionData\Models
git commit -m "feat: add Albion item recipe models"
```

---

### Task 3: Add Path Validation And Resolver

**Files:**
- Create: `LibAlbionData/Core/Exceptions.cs`
- Create: `LibAlbionData/Core/AlbionGameDataPaths.cs`
- Create: `LibAlbionData/Core/AlbionGamePathResolver.cs`
- Create: `LibAlbionData.Tests/Core/AlbionGamePathResolverTests.cs`

- [ ] **Step 1: Write failing resolver tests**

Create `LibAlbionData.Tests/Core/AlbionGamePathResolverTests.cs`:

```csharp
using LibAlbionData.Core;

namespace LibAlbionData.Tests.Core;

public sealed class AlbionGamePathResolverTests
{
    [Fact]
    public void ValidateGameRoot_ThrowsForMissingExe()
    {
        var root = Directory.CreateTempSubdirectory();

        var ex = Assert.Throws<AlbionGamePathInvalidException>(
            () => AlbionGameDataPaths.ValidateGameRoot(root.FullName));

        Assert.Contains("Albion-Online.exe", ex.Message);
    }

    [Fact]
    public void ValidateGameRoot_ThrowsForMissingItemsBin()
    {
        var root = Directory.CreateTempSubdirectory();
        File.WriteAllText(Path.Combine(root.FullName, "Albion-Online.exe"), "");

        var ex = Assert.Throws<AlbionGamePathInvalidException>(
            () => AlbionGameDataPaths.ValidateGameRoot(root.FullName));

        Assert.Contains("items.bin", ex.Message);
    }

    [Fact]
    public void ValidateGameRoot_ReturnsNormalizedPathForValidRoot()
    {
        var root = Directory.CreateTempSubdirectory();
        File.WriteAllText(Path.Combine(root.FullName, "Albion-Online.exe"), "");
        var gameData = Path.Combine(root.FullName, "Albion-Online_Data", "StreamingAssets", "GameData");
        Directory.CreateDirectory(gameData);
        File.WriteAllText(Path.Combine(gameData, "items.bin"), "");

        var result = AlbionGameDataPaths.ValidateGameRoot(root.FullName);

        Assert.Equal(Path.GetFullPath(root.FullName), result);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionGamePathResolverTests
```

Expected: compile fails because `LibAlbionData.Core` types do not exist.

- [ ] **Step 3: Add exceptions**

Create `LibAlbionData/Core/Exceptions.cs`:

```csharp
namespace LibAlbionData.Core;

public class AlbionDataException : Exception
{
    public AlbionDataException(string message) : base(message)
    {
    }

    public AlbionDataException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public sealed class AlbionGamePathNotFoundException : AlbionDataException
{
    public AlbionGamePathNotFoundException()
        : base("Albion Online game path could not be resolved. Configure the path explicitly.")
    {
    }
}

public sealed class AlbionGamePathInvalidException : AlbionDataException
{
    public AlbionGamePathInvalidException(string message) : base(message)
    {
    }
}
```

- [ ] **Step 4: Add path helpers**

Create `LibAlbionData/Core/AlbionGameDataPaths.cs`:

```csharp
namespace LibAlbionData.Core;

public static class AlbionGameDataPaths
{
    public const string GameExeName = "Albion-Online.exe";
    public const string GameDataRelativePath = "Albion-Online_Data/StreamingAssets/GameData";
    public const string ItemsFileName = "items.bin";
    public const string LocalizationFileName = "localization.bin";

    public static string ValidateGameRoot(string gameRootPath)
    {
        if (string.IsNullOrWhiteSpace(gameRootPath))
        {
            throw new AlbionGamePathInvalidException("Albion Online game path is empty.");
        }

        var fullPath = Path.GetFullPath(gameRootPath);
        var exePath = Path.Combine(fullPath, GameExeName);
        if (!File.Exists(exePath))
        {
            throw new AlbionGamePathInvalidException($"Albion Online executable was not found: {exePath}");
        }

        var itemsPath = GetGameDataFilePath(fullPath, ItemsFileName);
        if (!File.Exists(itemsPath))
        {
            throw new AlbionGamePathInvalidException($"Required Albion data file was not found: {itemsPath}");
        }

        return fullPath;
    }

    public static string GetGameDataFilePath(string gameRootPath, string fileName)
    {
        return Path.Combine(gameRootPath, GameDataRelativePath, fileName);
    }
}
```

- [ ] **Step 5: Add resolver**

Create `LibAlbionData/Core/AlbionGamePathResolver.cs`:

```csharp
namespace LibAlbionData.Core;

public sealed class AlbionGamePathResolver
{
    private static readonly string[] CommonGameRoots =
    [
        @"C:\Program Files (x86)\AlbionOnline\game",
        @"C:\Program Files\AlbionOnline\game"
    ];

    public bool TryResolve(out string gameRootPath)
    {
        foreach (var candidate in CommonGameRoots)
        {
            try
            {
                gameRootPath = AlbionGameDataPaths.ValidateGameRoot(candidate);
                return true;
            }
            catch (AlbionGamePathInvalidException)
            {
            }
        }

        gameRootPath = string.Empty;
        return false;
    }
}
```

- [ ] **Step 6: Run resolver tests**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionGamePathResolverTests
```

Expected: tests pass.

- [ ] **Step 7: Commit**

```powershell
git add .\LibAlbionData\Core .\LibAlbionData.Tests\Core
git commit -m "feat: add Albion game path resolver"
```

---

### Task 4: Add Localization Store

**Files:**
- Create: `LibAlbionData/Localization/AlbionLocalizationStore.cs`
- Create: `LibAlbionData.Tests/Localization/AlbionLocalizationStoreTests.cs`

- [ ] **Step 1: Write localization fallback tests**

Create `LibAlbionData.Tests/Localization/AlbionLocalizationStoreTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run tests to verify they fail**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionLocalizationStoreTests
```

Expected: compile fails because `AlbionLocalizationStore` does not exist.

- [ ] **Step 3: Implement localization store**

Create `LibAlbionData/Localization/AlbionLocalizationStore.cs`:

```csharp
using System.Xml.Linq;

namespace LibAlbionData.Localization;

public sealed class AlbionLocalizationStore
{
    public const string ItemPrefix = "@ITEMS_";
    public const string DescriptionPostfix = "_DESC";

    public static AlbionLocalizationStore Empty { get; } = new([], []);

    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _itemNames;
    private readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> _itemDescriptions;

    private AlbionLocalizationStore(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> itemNames,
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> itemDescriptions)
    {
        _itemNames = itemNames;
        _itemDescriptions = itemDescriptions;
    }

    public static AlbionLocalizationStore FromDocument(XDocument document)
    {
        var names = new Dictionary<string, IReadOnlyDictionary<string, string>>();
        var descriptions = new Dictionary<string, IReadOnlyDictionary<string, string>>();

        foreach (var tu in document.Descendants("tu"))
        {
            var tuid = (string?)tu.Attribute("tuid");
            if (string.IsNullOrWhiteSpace(tuid) || !tuid.StartsWith(ItemPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var languages = tu.Elements("tuv")
                .Select(tuv => new
                {
                    Lang = (string?)tuv.Attribute(XNamespace.Xml + "lang"),
                    Text = tuv.Element("seg")?.Value
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Lang) && x.Text is not null)
                .ToDictionary(x => x.Lang!, x => x.Text!);

            if (tuid.EndsWith(DescriptionPostfix, StringComparison.Ordinal))
            {
                descriptions[tuid] = languages;
            }
            else
            {
                names[tuid] = languages;
            }
        }

        return new AlbionLocalizationStore(names, descriptions);
    }

    public string ResolveItemName(string key, string language, string fallbackLanguage)
    {
        return Resolve(_itemNames, key, language, fallbackLanguage);
    }

    public string ResolveItemDescription(string key, string language, string fallbackLanguage)
    {
        return Resolve(_itemDescriptions, key, language, fallbackLanguage);
    }

    private static string Resolve(
        IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> source,
        string key,
        string language,
        string fallbackLanguage)
    {
        if (!source.TryGetValue(key, out var values))
        {
            return key;
        }

        if (values.TryGetValue(language, out var localized))
        {
            return localized;
        }

        return values.TryGetValue(fallbackLanguage, out var fallback)
            ? fallback
            : key;
    }
}
```

- [ ] **Step 4: Run localization tests**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionLocalizationStoreTests
```

Expected: tests pass.

- [ ] **Step 5: Commit**

```powershell
git add .\LibAlbionData\Localization .\LibAlbionData.Tests\Localization
git commit -m "feat: add Albion localization store"
```

---

### Task 5: Add Game File Reader

**Files:**
- Create: `LibAlbionData/Core/AlbionGameFileReader.cs`

- [ ] **Step 1: Implement encrypted bin reader**

Create `LibAlbionData/Core/AlbionGameFileReader.cs`:

```csharp
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;

namespace LibAlbionData.Core;

public sealed class AlbionGameFileReader
{
    private static readonly byte[] Key = [48, 239, 114, 71, 66, 242, 4, 50];
    private static readonly byte[] Iv = [14, 166, 220, 137, 219, 237, 220, 79];

    public async Task<XDocument> ReadEncryptedXmlAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var xml = await ReadEncryptedTextAsync(filePath, cancellationToken).ConfigureAwait(false);
        return XDocument.Parse(xml, LoadOptions.PreserveWhitespace);
    }

    public async Task<string> ReadEncryptedTextAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var encrypted = await File.ReadAllBytesAsync(filePath, cancellationToken).ConfigureAwait(false);

        using var des = DES.Create();
        des.Mode = CipherMode.CBC;
        des.Key = Key;
        des.IV = Iv;

        var decrypted = des.CreateDecryptor().TransformFinalBlock(encrypted, 0, encrypted.Length);

        await using var decryptedStream = new MemoryStream(decrypted);
        await using var gzipStream = new GZipStream(decryptedStream, CompressionMode.Decompress);
        await using var output = new MemoryStream();
        await gzipStream.CopyToAsync(output, cancellationToken).ConfigureAwait(false);

        var bytes = RemoveUtf8Bom(output.ToArray());
        return RemoveInvalidControlCharacters(Encoding.UTF8.GetString(bytes));
    }

    private static byte[] RemoveUtf8Bom(byte[] bytes)
    {
        return bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF
            ? bytes[3..]
            : bytes;
    }

    private static string RemoveInvalidControlCharacters(string input)
    {
        return new string(input.Where(c => !char.IsControl(c) || char.IsWhiteSpace(c)).ToArray());
    }
}
```

- [ ] **Step 2: Build**

Run:

```powershell
dotnet build .\LibAlbionData\LibAlbionData.csproj
```

Expected: build succeeds.

- [ ] **Step 3: Commit**

```powershell
git add .\LibAlbionData\Core\AlbionGameFileReader.cs
git commit -m "feat: add Albion encrypted file reader"
```

---

### Task 6: Add Item Loader XML Tests

**Files:**
- Create: `LibAlbionData.Tests/Items/AlbionItemLoaderTests.cs`

- [ ] **Step 1: Write item loader tests**

Create `LibAlbionData.Tests/Items/AlbionItemLoaderTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run tests to verify they fail**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionItemLoaderTests
```

Expected: compile fails because `AlbionItemLoader` does not exist.

- [ ] **Step 3: Commit failing tests**

```powershell
git add .\LibAlbionData.Tests\Items\AlbionItemLoaderTests.cs
git commit -m "test: define Albion item loader behavior"
```

---

### Task 7: Implement Item Loader

**Files:**
- Create: `LibAlbionData/Items/AlbionItemLoader.cs`

- [ ] **Step 1: Implement item loader**

Create `LibAlbionData/Items/AlbionItemLoader.cs`:

```csharp
using System.Globalization;
using System.Xml.Linq;
using LibAlbionData.Localization;
using LibAlbionData.Models;

namespace LibAlbionData.Items;

public sealed class AlbionItemLoader
{
    private readonly AlbionLocalizationStore _localization;
    private readonly string _language;
    private readonly string _fallbackLanguage;

    public AlbionItemLoader(AlbionLocalizationStore localization, string language, string fallbackLanguage)
    {
        _localization = localization;
        _language = language;
        _fallbackLanguage = fallbackLanguage;
    }

    public IReadOnlyList<AlbionItem> LoadFromDocument(XDocument document)
    {
        var drafts = new List<ItemDraft>();

        foreach (var element in document.Root?.Elements() ?? [])
        {
            var uniqueName = AttributeValue(element, "uniquename");
            if (string.IsNullOrWhiteSpace(uniqueName))
            {
                continue;
            }

            drafts.Add(CreateBaseDraft(element, uniqueName));

            foreach (var enchantment in element.Element("enchantments")?.Elements("enchantment") ?? [])
            {
                var enchantmentLevel = ParseInt(AttributeValue(enchantment, "enchantmentlevel")) ?? 0;
                if (enchantmentLevel <= 0)
                {
                    continue;
                }

                drafts.Add(CreateEnchantmentDraft(element, enchantment, uniqueName, enchantmentLevel));
            }
        }

        var itemsById = drafts.ToDictionary(draft => draft.ItemId, draft => draft.ToItem());

        return drafts
            .Select(draft => draft.Resolve(itemsById))
            .ToList();
    }

    private ItemDraft CreateBaseDraft(XElement element, string uniqueName)
    {
        return new ItemDraft(
            ItemId: uniqueName,
            BaseUniqueName: uniqueName,
            NodeType: element.Name.LocalName,
            Name: ResolveName(element, uniqueName),
            Description: ResolveDescription(element, uniqueName),
            Tier: ParseInt(AttributeValue(element, "tier")),
            EnchantmentLevel: 0,
            SlotType: AttributeValue(element, "slottype"),
            ShopCategory: AttributeValue(element, "shopcategory"),
            ShopSubCategory1: AttributeValue(element, "shopsubcategory1"),
            ShopSubCategory2: AttributeValue(element, "shopsubcategory2"),
            CraftingCategory: AttributeValue(element, "craftingcategory"),
            SpellUniqueNames: ReadSpellUniqueNames(element),
            SpellListReference: AttributeValue(element.Element("craftingspelllist"), "reference"),
            RawAttributes: ReadAttributes(element),
            CraftingRecipe: ReadCraftingRecipe(element.Element("craftingrequirements")),
            UpgradeRecipe: null);
    }

    private ItemDraft CreateEnchantmentDraft(XElement baseElement, XElement enchantment, string uniqueName, int enchantmentLevel)
    {
        var itemId = $"{uniqueName}@{enchantmentLevel}";
        var mergedAttributes = ReadAttributes(baseElement)
            .Concat(ReadAttributes(enchantment))
            .GroupBy(pair => pair.Key)
            .ToDictionary(group => group.Key, group => group.Last().Value);

        return new ItemDraft(
            ItemId: itemId,
            BaseUniqueName: uniqueName,
            NodeType: baseElement.Name.LocalName,
            Name: ResolveName(baseElement, uniqueName),
            Description: ResolveDescription(baseElement, uniqueName),
            Tier: ParseInt(AttributeValue(baseElement, "tier")),
            EnchantmentLevel: enchantmentLevel,
            SlotType: AttributeValue(baseElement, "slottype"),
            ShopCategory: AttributeValue(baseElement, "shopcategory"),
            ShopSubCategory1: AttributeValue(baseElement, "shopsubcategory1"),
            ShopSubCategory2: AttributeValue(baseElement, "shopsubcategory2"),
            CraftingCategory: AttributeValue(baseElement, "craftingcategory"),
            SpellUniqueNames: ReadSpellUniqueNames(baseElement),
            SpellListReference: AttributeValue(baseElement.Element("craftingspelllist"), "reference"),
            RawAttributes: mergedAttributes,
            CraftingRecipe: ReadCraftingRecipe(enchantment.Element("craftingrequirements")),
            UpgradeRecipe: ReadUpgradeRecipe(enchantment.Element("upgraderequirements"), uniqueName, enchantmentLevel));
    }

    private string ResolveName(XElement element, string uniqueName)
    {
        var key = AttributeValue(element, "descvariable0") ?? $"@ITEMS_{uniqueName}";
        return _localization.ResolveItemName(key, _language, _fallbackLanguage);
    }

    private string ResolveDescription(XElement element, string uniqueName)
    {
        var key = AttributeValue(element, "descriptionlocatag") ?? $"@ITEMS_{uniqueName}_DESC";
        return _localization.ResolveItemDescription(key, _language, _fallbackLanguage);
    }

    private static RecipeDraft? ReadCraftingRecipe(XElement? element)
    {
        if (element is null)
        {
            return null;
        }

        return new RecipeDraft(
            Ingredients: element.Elements("craftresource").Select(ReadIngredient).ToList(),
            CraftingFocus: ParseInt(AttributeValue(element, "craftingfocus")),
            Time: ParseDecimal(AttributeValue(element, "time")),
            Silver: ParseDecimal(AttributeValue(element, "silver")),
            AmountCrafted: ParseInt(AttributeValue(element, "amountcrafted")),
            RawAttributes: ReadAttributes(element));
    }

    private static UpgradeRecipeDraft? ReadUpgradeRecipe(XElement? element, string baseUniqueName, int targetEnchantmentLevel)
    {
        if (element is null)
        {
            return null;
        }

        var sourceId = targetEnchantmentLevel == 1
            ? baseUniqueName
            : $"{baseUniqueName}@{targetEnchantmentLevel - 1}";

        var targetId = $"{baseUniqueName}@{targetEnchantmentLevel}";

        return new UpgradeRecipeDraft(
            SourceItemId: sourceId,
            TargetItemId: targetId,
            Ingredients: element.Elements("upgraderesource").Select(ReadIngredient).ToList(),
            RawAttributes: ReadAttributes(element));
    }

    private static IngredientDraft ReadIngredient(XElement element)
    {
        return new IngredientDraft(
            ItemId: AttributeValue(element, "uniquename") ?? string.Empty,
            Count: ParseDecimal(AttributeValue(element, "count")) ?? 0m,
            EnchantmentLevel: ParseInt(AttributeValue(element, "enchantmentlevel")),
            RawAttributes: ReadAttributes(element));
    }

    private static IReadOnlyList<string> ReadSpellUniqueNames(XElement element)
    {
        var list = element.Element("craftingspelllist");
        if (list is null || AttributeValue(list, "reference") is not null)
        {
            return [];
        }

        return list.Elements("craftspell")
            .Select(spell => AttributeValue(spell, "uniquename"))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value!)
            .ToList();
    }

    private static IReadOnlyDictionary<string, string> ReadAttributes(XElement element)
    {
        return element.Attributes().ToDictionary(attribute => attribute.Name.LocalName, attribute => attribute.Value);
    }

    private static string? AttributeValue(XElement? element, string name)
    {
        return (string?)element?.Attribute(name);
    }

    private static int? ParseInt(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private static decimal? ParseDecimal(string? value)
    {
        return decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
    }

    private sealed record ItemDraft(
        string ItemId,
        string BaseUniqueName,
        string NodeType,
        string? Name,
        string? Description,
        int? Tier,
        int EnchantmentLevel,
        string? SlotType,
        string? ShopCategory,
        string? ShopSubCategory1,
        string? ShopSubCategory2,
        string? CraftingCategory,
        IReadOnlyList<string> SpellUniqueNames,
        string? SpellListReference,
        IReadOnlyDictionary<string, string> RawAttributes,
        RecipeDraft? CraftingRecipe,
        UpgradeRecipeDraft? UpgradeRecipe)
    {
        public AlbionItem ToItem()
        {
            return new AlbionItem
            {
                ItemId = ItemId,
                BaseUniqueName = BaseUniqueName,
                NodeType = NodeType,
                Name = Name,
                Description = Description,
                Tier = Tier,
                EnchantmentLevel = EnchantmentLevel,
                SlotType = SlotType,
                ShopCategory = ShopCategory,
                ShopSubCategory1 = ShopSubCategory1,
                ShopSubCategory2 = ShopSubCategory2,
                CraftingCategory = CraftingCategory,
                SpellUniqueNames = SpellUniqueNames,
                SpellListReference = SpellListReference,
                RawAttributes = RawAttributes
            };
        }

        public AlbionItem Resolve(IReadOnlyDictionary<string, AlbionItem> itemsById)
        {
            return ToItem() with
            {
                CraftingRecipe = CraftingRecipe?.Resolve(itemsById),
                UpgradeRecipe = UpgradeRecipe?.Resolve(itemsById)
            };
        }
    }

    private sealed record RecipeDraft(
        IReadOnlyList<IngredientDraft> Ingredients,
        int? CraftingFocus,
        decimal? Time,
        decimal? Silver,
        int? AmountCrafted,
        IReadOnlyDictionary<string, string> RawAttributes)
    {
        public AlbionCraftingRecipe Resolve(IReadOnlyDictionary<string, AlbionItem> itemsById)
        {
            return new AlbionCraftingRecipe
            {
                Ingredients = Ingredients.Select(ingredient => ingredient.Resolve(itemsById)).ToList(),
                CraftingFocus = CraftingFocus,
                Time = Time,
                Silver = Silver,
                AmountCrafted = AmountCrafted,
                RawAttributes = RawAttributes
            };
        }
    }

    private sealed record UpgradeRecipeDraft(
        string SourceItemId,
        string TargetItemId,
        IReadOnlyList<IngredientDraft> Ingredients,
        IReadOnlyDictionary<string, string> RawAttributes)
    {
        public AlbionUpgradeRecipe Resolve(IReadOnlyDictionary<string, AlbionItem> itemsById)
        {
            return new AlbionUpgradeRecipe
            {
                SourceItem = itemsById[SourceItemId],
                TargetItem = itemsById[TargetItemId],
                Ingredients = Ingredients.Select(ingredient => ingredient.Resolve(itemsById)).ToList(),
                RawAttributes = RawAttributes
            };
        }
    }

    private sealed record IngredientDraft(
        string ItemId,
        decimal Count,
        int? EnchantmentLevel,
        IReadOnlyDictionary<string, string> RawAttributes)
    {
        public AlbionCraftingIngredient Resolve(IReadOnlyDictionary<string, AlbionItem> itemsById)
        {
            return new AlbionCraftingIngredient
            {
                Item = itemsById[ItemId],
                Count = Count,
                EnchantmentLevel = EnchantmentLevel,
                RawAttributes = RawAttributes
            };
        }
    }
}
```

- [ ] **Step 2: Run item loader tests**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionItemLoaderTests
```

Expected: tests pass.

- [ ] **Step 3: Commit**

```powershell
git add .\LibAlbionData\Items\AlbionItemLoader.cs
git commit -m "feat: parse Albion items and recipes"
```

---

### Task 8: Add AlbionData Facade

**Files:**
- Create: `LibAlbionData/AlbionData.cs`
- Create: `LibAlbionData.Tests/AlbionDataTests.cs`

- [ ] **Step 1: Write facade state tests**

Create `LibAlbionData.Tests/AlbionDataTests.cs`:

```csharp
using LibAlbionData;
using LibAlbionData.Core;

namespace LibAlbionData.Tests;

public sealed class AlbionDataTests
{
    [Fact]
    public void Constructor_UsesConfiguredLanguage()
    {
        var albion = new AlbionData(path: null, lang: "EN-US", resolvePath: false);

        Assert.Equal("EN-US", albion.Language);
        Assert.Null(albion.GameRootPath);
    }

    [Fact]
    public void SetLang_UpdatesLanguage()
    {
        var albion = new AlbionData(path: null, resolvePath: false);

        albion.SetLang("EN-US");

        Assert.Equal("EN-US", albion.Language);
    }

    [Fact]
    public void SetPath_ValidatesPath()
    {
        var albion = new AlbionData(path: null, resolvePath: false);

        Assert.Throws<AlbionGamePathInvalidException>(() => albion.SetPath("Z:\\missing\\albion"));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionDataTests
```

Expected: compile fails because `AlbionData` does not exist.

- [ ] **Step 3: Implement facade**

Create `LibAlbionData/AlbionData.cs`:

```csharp
using LibAlbionData.Core;
using LibAlbionData.Items;
using LibAlbionData.Localization;
using LibAlbionData.Models;

namespace LibAlbionData;

public sealed class AlbionData
{
    public const string DefaultLanguage = "ES-ES";
    public const string DefaultFallbackLanguage = "EN-US";

    private readonly AlbionGamePathResolver _pathResolver;
    private readonly AlbionGameFileReader _fileReader;
    private readonly string _fallbackLanguage;

    private AlbionLocalizationStore? _localization;
    private IReadOnlyList<AlbionItem>? _items;

    public AlbionData(
        string? path = null,
        string lang = DefaultLanguage,
        string fallbackLang = DefaultFallbackLanguage,
        bool resolvePath = true)
        : this(new AlbionGamePathResolver(), new AlbionGameFileReader(), path, lang, fallbackLang, resolvePath)
    {
    }

    internal AlbionData(
        AlbionGamePathResolver pathResolver,
        AlbionGameFileReader fileReader,
        string? path,
        string lang,
        string fallbackLang,
        bool resolvePath)
    {
        _pathResolver = pathResolver;
        _fileReader = fileReader;
        _fallbackLanguage = fallbackLang;
        Language = lang;

        if (!string.IsNullOrWhiteSpace(path))
        {
            GameRootPath = AlbionGameDataPaths.ValidateGameRoot(path);
        }
        else if (resolvePath && _pathResolver.TryResolve(out var resolvedPath))
        {
            GameRootPath = resolvedPath;
        }
    }

    public string? GameRootPath { get; private set; }
    public string Language { get; private set; }

    public void SetPath(string path)
    {
        GameRootPath = AlbionGameDataPaths.ValidateGameRoot(path);
        _localization = null;
        _items = null;
    }

    public void SetLang(string lang)
    {
        if (string.IsNullOrWhiteSpace(lang))
        {
            throw new ArgumentException("Language cannot be empty.", nameof(lang));
        }

        Language = lang;
        _items = null;
    }

    public async Task<IReadOnlyList<AlbionItem>> LoadItemsAsync(CancellationToken cancellationToken = default)
    {
        if (_items is not null)
        {
            return _items;
        }

        var gameRootPath = RequireGameRootPath();
        var localization = await LoadLocalizationAsync(gameRootPath, cancellationToken).ConfigureAwait(false);
        var itemsPath = AlbionGameDataPaths.GetGameDataFilePath(gameRootPath, AlbionGameDataPaths.ItemsFileName);
        var itemsDocument = await _fileReader.ReadEncryptedXmlAsync(itemsPath, cancellationToken).ConfigureAwait(false);
        var loader = new AlbionItemLoader(localization, Language, _fallbackLanguage);

        _items = loader.LoadFromDocument(itemsDocument);
        return _items;
    }

    private async Task<AlbionLocalizationStore> LoadLocalizationAsync(string gameRootPath, CancellationToken cancellationToken)
    {
        if (_localization is not null)
        {
            return _localization;
        }

        var localizationPath = AlbionGameDataPaths.GetGameDataFilePath(gameRootPath, AlbionGameDataPaths.LocalizationFileName);
        if (!File.Exists(localizationPath))
        {
            _localization = AlbionLocalizationStore.Empty;
            return _localization;
        }

        var document = await _fileReader.ReadEncryptedXmlAsync(localizationPath, cancellationToken).ConfigureAwait(false);
        _localization = AlbionLocalizationStore.FromDocument(document);
        return _localization;
    }

    private string RequireGameRootPath()
    {
        return GameRootPath ?? throw new AlbionGamePathNotFoundException();
    }
}
```

- [ ] **Step 4: Run facade tests**

Run:

```powershell
dotnet test .\LibAlbionData.Tests\LibAlbionData.Tests.csproj --filter AlbionDataTests
```

Expected: tests pass.

- [ ] **Step 5: Commit**

```powershell
git add .\LibAlbionData\AlbionData.cs .\LibAlbionData.Tests\AlbionDataTests.cs
git commit -m "feat: add AlbionData facade"
```

---

### Task 9: Verify Full Solution

**Files:**
- Review all changed files.

- [ ] **Step 1: Run all tests**

Run:

```powershell
dotnet test .\LibSolutions.sln
```

Expected: all tests pass.

- [ ] **Step 2: Build solution**

Run:

```powershell
dotnet build .\LibSolutions.sln
```

Expected: build succeeds.

- [ ] **Step 3: Check git status**

Run:

```powershell
git status --short
```

Expected: only intentionally ignored or analysis artifacts remain untracked, such as `artifacts/`.

- [ ] **Step 4: Commit any final fixes**

If verification required fixes, commit them:

```powershell
git add .\LibAlbionData .\LibAlbionData.Tests .\LibSolutions.sln
git commit -m "test: verify LibAlbionData item loading"
```

Expected: no commit is needed if all previous tasks already passed and no files changed.

---

## Self-Review

- Spec coverage: `AlbionData`, path resolver, file reader, localization, all item variants, recipes, upgrade recipes, categories, spell references, and raw attributes each have a task.
- Scope: `spells.bin`, maps, images, inherited spell resolution, and broad disk search remain out of scope.
- Type consistency: model names and property names match the approved spec.
- Testability: unit tests use XML fixtures and temporary directories, so they do not require a real Albion install.
