# EmojiPicker Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build `LibWpfControls` — a WPF custom control library with a reusable `EmojiPicker` control — and integrate it into Albion App replacing the obsolete `Emoji.Wpf 0.3.4` package.

**Architecture:** Custom Control (not UserControl) with `DefaultStyleKey` pointing to `Themes/Generic.xaml`; catalog is static generated code (~4,700 emojis); prefix search index built lazily at first access; all internal state (`ObservableCollection<EmojiItem>`, `_searchText`) lives in the control class — no ViewModel.

**Tech Stack:** .NET 9, WPF (`net9.0-windows`), `CommunityToolkit.Mvvm 8.4.2`, `VirtualizingWrapPanel 2.3.1`, `xUnit 2.9.3` (tests for EmojiService)

---

## File Map

### New — LibWpfControls (library)
| Path | Responsibility |
|---|---|
| `LibWpfControls/LibWpfControls.csproj` | WPF ClassLib, net9.0-windows |
| `LibWpfControls/Properties/AssemblyInfo.cs` | `[ThemeInfo]` attribute |
| `LibWpfControls/Themes/Generic.xaml` | Default ControlTemplate |
| `LibWpfControls/EmojiPicker/Catalog/EmojiCategory.cs` | 9-value public enum |
| `LibWpfControls/EmojiPicker/Catalog/EmojiItem.cs` | Immutable emoji record |
| `LibWpfControls/EmojiPicker/Catalog/EmojiService.cs` | Lazy catalog + prefix search index |
| `LibWpfControls/EmojiPicker/Catalog/Generated/EmojiCatalog.g.cs` | Generated: 4,700 `EmojiItem` entries |
| `LibWpfControls/EmojiPicker/Catalog/Generated/EmojiKeywords.g.cs` | Generated: keyword arrays per emoji |
| `LibWpfControls/EmojiPicker/Catalog/Generated/UnicodeVersion.g.cs` | Generated: version constant |
| `LibWpfControls/EmojiPicker/EmojiPicker.cs` | Control class: all DPs, state, template logic |

### New — GenerateCatalog (one-time tool)
| Path | Responsibility |
|---|---|
| `LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj` | Console app, net9.0 (no WPF) |
| `LibWpfControls/tools/GenerateCatalog/Program.cs` | Parser + emitter for .g.cs files |
| `LibWpfControls/tools/GenerateCatalog/emoji-test.txt` | Unicode 15.1 source (downloaded once) |

### New — LibWpfControls.Tests
| Path | Responsibility |
|---|---|
| `LibWpfControls.Tests/LibWpfControls.Tests.csproj` | xUnit, net9.0-windows |
| `LibWpfControls.Tests/EmojiServiceTests.cs` | Search and catalog tests |

### Modified — Albion App / MainApp
| Path | Change |
|---|---|
| `MainApp/MainApp.csproj` | Add ProjectReference, remove Emoji.Wpf |
| `MainApp/src/4Groups/GroupEditorDialogV.xaml` | Replace `emoji:Picker` → `controls:EmojiPicker` |
| `MainApp/src/4Groups/GroupEditorDialogV.xaml.cs` | Remove `OnEmojiButtonClick`, `OnEmojiPicked`, `using Emoji.Wpf` |
| `MainApp/src/4Groups/GroupSlotVm.cs` | Remove `IsPickerOpen` property |
| `MainApp/src/4Groups/GroupsV.xaml` | Replace `emoji:TextBlock` → plain `TextBlock` |
| `MainApp/src/5Events/EventsV.xaml` | Replace `emoji:TextBlock` → plain `TextBlock` |

---

## Task 1 — LibWpfControls project scaffold

**Files:**
- Create: `LibWpfControls/LibWpfControls.csproj`
- Create: `LibWpfControls/Properties/AssemblyInfo.cs`
- Create: `LibWpfControls/Themes/Generic.xaml`
- Modify: `LibSolutions.sln`

- [ ] **Step 1: Create directory structure**

```powershell
# Run from C:\Users\z1705\RiderProjects\LibSolutions\
New-Item -ItemType Directory -Force -Path "LibWpfControls/Properties"
New-Item -ItemType Directory -Force -Path "LibWpfControls/Themes"
New-Item -ItemType Directory -Force -Path "LibWpfControls/EmojiPicker/Catalog/Generated"
New-Item -ItemType Directory -Force -Path "LibWpfControls/tools/GenerateCatalog"
```

- [ ] **Step 2: Create LibWpfControls.csproj**

`LibWpfControls/LibWpfControls.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWpf>true</UseWpf>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>LibWpfControls</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <!-- Exclude the one-time generator tool from this library's compilation -->
    <Compile Remove="tools/**/*.cs" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.2" />
    <PackageReference Include="VirtualizingWrapPanel" Version="2.3.1" />
  </ItemGroup>

</Project>
```

- [ ] **Step 3: Create AssemblyInfo.cs**

`LibWpfControls/Properties/AssemblyInfo.cs`:
```csharp
using System.Windows;

[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]
```

- [ ] **Step 4: Create empty Generic.xaml**

`LibWpfControls/Themes/Generic.xaml`:
```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <!-- EmojiPicker default template — added in Task 7 -->
</ResourceDictionary>
```

- [ ] **Step 5: Add to solution**

```powershell
# Run from C:\Users\z1705\RiderProjects\LibSolutions\
dotnet sln add LibWpfControls/LibWpfControls.csproj
```

- [ ] **Step 6: Verify it builds**

```powershell
dotnet build LibWpfControls/LibWpfControls.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 7: Commit**

```powershell
git add LibWpfControls/ LibSolutions.sln
git commit -m "feat: scaffold LibWpfControls WPF custom control library"
```

---

## Task 2 — Data types: EmojiCategory + EmojiItem

**Files:**
- Create: `LibWpfControls/EmojiPicker/Catalog/EmojiCategory.cs`
- Create: `LibWpfControls/EmojiPicker/Catalog/EmojiItem.cs`

- [ ] **Step 1: Create EmojiCategory.cs**

`LibWpfControls/EmojiPicker/Catalog/EmojiCategory.cs`:
```csharp
namespace LibWpfControls.EmojiPicker;

public enum EmojiCategory
{
    SmileysAndEmotion,
    PeopleAndBody,
    AnimalsAndNature,
    FoodAndDrink,
    TravelAndPlaces,
    Activities,
    Objects,
    Symbols,
    Flags,
}
```

- [ ] **Step 2: Create EmojiItem.cs**

`LibWpfControls/EmojiPicker/Catalog/EmojiItem.cs`:
```csharp
namespace LibWpfControls.EmojiPicker;

public sealed record EmojiItem(
    string        Value,      // e.g. "😀" — always string, never char (handles ZWJ sequences)
    string        Name,       // e.g. "grinning face"
    EmojiCategory Category,
    string[]      Keywords);  // e.g. ["grinning","face","smile","happy"]
```

- [ ] **Step 3: Verify build**

```powershell
dotnet build LibWpfControls/LibWpfControls.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 4: Commit**

```powershell
git add LibWpfControls/EmojiPicker/
git commit -m "feat: add EmojiCategory enum and EmojiItem record"
```

---

## Task 3 — GenerateCatalog tool

**Files:**
- Create: `LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj`
- Create: `LibWpfControls/tools/GenerateCatalog/Program.cs`

- [ ] **Step 1: Create GenerateCatalog.csproj**

`LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>GenerateCatalog</RootNamespace>
  </PropertyGroup>

</Project>
```

- [ ] **Step 2: Add tool to solution**

```powershell
dotnet sln add LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj
```

- [ ] **Step 3: Create Program.cs**

`LibWpfControls/tools/GenerateCatalog/Program.cs`:
```csharp
using System.Text;
using System.Text.RegularExpressions;

// ── Argument parsing ─────────────────────────────────────────────────────────
var argMap = new Dictionary<string, string>();
for (int i = 0; i < args.Length - 1; i += 2)
    argMap[args[i]] = args[i + 1];

if (!argMap.TryGetValue("--input", out var inputPath) ||
    !argMap.TryGetValue("--output", out var outputPath))
{
    Console.Error.WriteLine("Usage: GenerateCatalog --input <emoji-test.txt> --output <dir/>");
    return 1;
}

Directory.CreateDirectory(outputPath);

// ── Parse ────────────────────────────────────────────────────────────────────
var emojis  = ParseEmojiFile(inputPath);
Console.WriteLine($"Parsed {emojis.Count} fully-qualified emojis.");

// ── Emit ─────────────────────────────────────────────────────────────────────
EmitCatalog(emojis,  outputPath);
EmitKeywords(emojis, outputPath);
EmitVersion(outputPath);
Console.WriteLine($"Generated 3 files in {outputPath}");
return 0;

// ── Helpers ──────────────────────────────────────────────────────────────────

static List<EmojiEntry> ParseEmojiFile(string path)
{
    var result       = new List<EmojiEntry>();
    var versionRegex = new Regex(@" E\d+\.\d+ ", RegexOptions.Compiled);
    var currentGroup    = "";
    var currentSubgroup = "";

    foreach (var line in File.ReadLines(path))
    {
        if (line.StartsWith("# group:"))
        {
            currentGroup = line["# group:".Length..].Trim();
            continue;
        }
        if (line.StartsWith("# subgroup:"))
        {
            currentSubgroup = line["# subgroup:".Length..].Trim();
            continue;
        }
        if (!line.Contains("; fully-qualified"))
            continue;

        var hashIdx = line.IndexOf('#');
        if (hashIdx < 0) continue;

        var afterHash = line[(hashIdx + 1)..].Trim();
        // afterHash = "😀 E1.0 grinning face"

        var m = versionRegex.Match(afterHash);
        if (!m.Success) continue;

        var emojiValue = afterHash[..m.Index].Trim();
        var name       = afterHash[(m.Index + m.Length)..].Trim();

        var category = MapCategory(currentGroup);
        if (category is null) continue; // skip "Component" (skin tones, hair)

        var keywords = Tokenize(name + " " + currentSubgroup);
        result.Add(new(emojiValue, name, category.Value, keywords));
    }
    return result;
}

static LocalEmojiCategory? MapCategory(string group) => group switch
{
    "Smileys & Emotion" => LocalEmojiCategory.SmileysAndEmotion,
    "People & Body"     => LocalEmojiCategory.PeopleAndBody,
    "Animals & Nature"  => LocalEmojiCategory.AnimalsAndNature,
    "Food & Drink"      => LocalEmojiCategory.FoodAndDrink,
    "Travel & Places"   => LocalEmojiCategory.TravelAndPlaces,
    "Activities"        => LocalEmojiCategory.Activities,
    "Objects"           => LocalEmojiCategory.Objects,
    "Symbols"           => LocalEmojiCategory.Symbols,
    "Flags"             => LocalEmojiCategory.Flags,
    _                   => null,
};

static string[] Tokenize(string text)
    => Regex.Split(text.ToLowerInvariant(), @"[\s\-:,\./&'""()]+")
            .Where(t => t.Length > 1)
            .Distinct()
            .ToArray();

static void EmitCatalog(List<EmojiEntry> emojis, string outputPath)
{
    var sb = new StringBuilder();
    sb.AppendLine("// <auto-generated/>");
    sb.AppendLine("// Do not edit manually — re-run tools/GenerateCatalog to regenerate.");
    sb.AppendLine();
    sb.AppendLine("namespace LibWpfControls.EmojiPicker;");
    sb.AppendLine();
    sb.AppendLine("internal static class EmojiCatalog");
    sb.AppendLine("{");
    sb.AppendLine("    internal static readonly EmojiItem[] All =");
    sb.AppendLine("    [");
    for (int i = 0; i < emojis.Count; i++)
    {
        var e    = emojis[i];
        var val  = e.Value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        var name = e.Name.Replace("\\", "\\\\").Replace("\"", "\\\"");
        sb.AppendLine($"        new(\"{val}\", \"{name}\", EmojiCategory.{e.Category}, EmojiKeywords.K{i}),");
    }
    sb.AppendLine("    ];");
    sb.AppendLine("}");
    File.WriteAllText(Path.Combine(outputPath, "EmojiCatalog.g.cs"), sb.ToString(), Encoding.UTF8);
}

static void EmitKeywords(List<EmojiEntry> emojis, string outputPath)
{
    var sb = new StringBuilder();
    sb.AppendLine("// <auto-generated/>");
    sb.AppendLine("// Do not edit manually.");
    sb.AppendLine();
    sb.AppendLine("namespace LibWpfControls.EmojiPicker;");
    sb.AppendLine();
    sb.AppendLine("internal static class EmojiKeywords");
    sb.AppendLine("{");
    for (int i = 0; i < emojis.Count; i++)
    {
        var kws = string.Join(", ", emojis[i].Keywords.Select(k => $"\"{k}\""));
        sb.AppendLine($"    internal static readonly string[] K{i} = [{kws}];");
    }
    sb.AppendLine("}");
    File.WriteAllText(Path.Combine(outputPath, "EmojiKeywords.g.cs"), sb.ToString(), Encoding.UTF8);
}

static void EmitVersion(string outputPath)
{
    var content = $"""
        // <auto-generated/>
        // Do not edit manually.

        namespace LibWpfControls.EmojiPicker;

        internal static class UnicodeVersion
        {{
            internal const string Version     = "15.1";
            internal const string GeneratedAt = "{DateTime.Now:yyyy-MM-dd}";
        }}
        """;
    File.WriteAllText(Path.Combine(outputPath, "UnicodeVersion.g.cs"), content, Encoding.UTF8);
}

// ── Local types (mirroring LibWpfControls, no project reference needed) ─────

record EmojiEntry(string Value, string Name, LocalEmojiCategory Category, string[] Keywords);

enum LocalEmojiCategory
{
    SmileysAndEmotion, PeopleAndBody, AnimalsAndNature, FoodAndDrink,
    TravelAndPlaces, Activities, Objects, Symbols, Flags,
}
```

- [ ] **Step 4: Verify tool builds**

```powershell
dotnet build LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 5: Commit**

```powershell
git add LibWpfControls/tools/
git commit -m "feat: add GenerateCatalog tool for emoji .g.cs generation"
```

---

## Task 4 — Acquire emoji-test.txt and run generator

**Files:**
- Create: `LibWpfControls/tools/GenerateCatalog/emoji-test.txt` (downloaded)
- Create (generated): `LibWpfControls/EmojiPicker/Catalog/Generated/EmojiCatalog.g.cs`
- Create (generated): `LibWpfControls/EmojiPicker/Catalog/Generated/EmojiKeywords.g.cs`
- Create (generated): `LibWpfControls/EmojiPicker/Catalog/Generated/UnicodeVersion.g.cs`

- [ ] **Step 1: Download emoji-test.txt**

```powershell
# Run from C:\Users\z1705\RiderProjects\LibSolutions\
Invoke-WebRequest `
    -Uri "https://unicode.org/Public/emoji/15.1/emoji-test.txt" `
    -OutFile "LibWpfControls/tools/GenerateCatalog/emoji-test.txt"
```

Expected: file created, roughly 200 KB.

- [ ] **Step 2: Run the generator**

```powershell
dotnet run --project LibWpfControls/tools/GenerateCatalog/GenerateCatalog.csproj -- `
    --input  LibWpfControls/tools/GenerateCatalog/emoji-test.txt `
    --output LibWpfControls/EmojiPicker/Catalog/Generated/
```

Expected output:
```
Parsed 3782 fully-qualified emojis.   ← approx, Component group excluded
Generated 3 files in LibWpfControls/EmojiPicker/Catalog/Generated/
```

- [ ] **Step 3: Spot-check generated files**

```powershell
# First 5 lines of catalog
Get-Content "LibWpfControls/EmojiPicker/Catalog/Generated/EmojiCatalog.g.cs" | Select-Object -First 10
# First line of version file
Get-Content "LibWpfControls/EmojiPicker/Catalog/Generated/UnicodeVersion.g.cs"
```

Expected: valid C# with `new("😀", "grinning face", EmojiCategory.SmileysAndEmotion, EmojiKeywords.K0),`

- [ ] **Step 4: Verify LibWpfControls builds with generated files**

```powershell
dotnet build LibWpfControls/LibWpfControls.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 5: Commit**

```powershell
git add LibWpfControls/tools/GenerateCatalog/emoji-test.txt
git add LibWpfControls/EmojiPicker/Catalog/Generated/
git commit -m "feat: generate emoji catalog from Unicode 15.1 source (~3700 emojis)"
```

---

## Task 5 — EmojiService + unit tests

**Files:**
- Create: `LibWpfControls/EmojiPicker/Catalog/EmojiService.cs`
- Create: `LibWpfControls.Tests/LibWpfControls.Tests.csproj`
- Create: `LibWpfControls.Tests/EmojiServiceTests.cs`

- [ ] **Step 1: Write the failing tests first**

Create `LibWpfControls.Tests/LibWpfControls.Tests.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net9.0-windows</TargetFramework>
    <UseWpf>true</UseWpf>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk"       Version="17.12.0" />
    <PackageReference Include="xunit"                        Version="2.9.3" />
    <PackageReference Include="xunit.runner.visualstudio"    Version="2.8.2">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\LibWpfControls\LibWpfControls.csproj" />
  </ItemGroup>

</Project>
```

Create `LibWpfControls.Tests/EmojiServiceTests.cs`:
```csharp
using LibWpfControls.EmojiPicker;
using Xunit;

namespace LibWpfControls.Tests;

public class EmojiServiceTests
{
    [Fact]
    public void All_ReturnsNonEmptyList()
    {
        var all = EmojiService.All;
        Assert.NotEmpty(all);
        Assert.True(all.Count > 3000);
    }

    [Fact]
    public void All_FirstEntry_IsGrinningFace()
    {
        var first = EmojiService.All[0];
        Assert.Equal("😀", first.Value);
        Assert.Equal("grinning face", first.Name);
        Assert.Equal(EmojiCategory.SmileysAndEmotion, first.Category);
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsAll()
    {
        var result = EmojiService.Search("");
        Assert.Equal(EmojiService.All.Count, result.Count);
    }

    [Fact]
    public void Search_WhitespaceQuery_ReturnsAll()
    {
        var result = EmojiService.Search("   ");
        Assert.Equal(EmojiService.All.Count, result.Count);
    }

    [Fact]
    public void Search_PrefixSmil_ReturnsSmileEmojis()
    {
        var result = EmojiService.Search("smil");
        Assert.NotEmpty(result);
        // All results must have "smil" as prefix of at least one keyword
        foreach (var item in result)
            Assert.Contains(item.Keywords, kw => kw.StartsWith("smil", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Search_FullWord_ReturnsMatchingEmojis()
    {
        var result = EmojiService.Search("heart");
        Assert.NotEmpty(result);
    }

    [Fact]
    public void Search_UnknownQuery_ReturnsEmpty()
    {
        var result = EmojiService.Search("zzzznotaword");
        Assert.Empty(result);
    }

    [Fact]
    public void ByCategory_ContainsAllNineCategories()
    {
        var byCategory = EmojiService.ByCategory;
        foreach (EmojiCategory cat in Enum.GetValues<EmojiCategory>())
            Assert.True(byCategory.ContainsKey(cat), $"Missing category: {cat}");
    }

    [Fact]
    public void ByCategory_SmileysAndEmotion_IsNonEmpty()
    {
        var smileys = EmojiService.ByCategory[EmojiCategory.SmileysAndEmotion];
        Assert.NotEmpty(smileys);
        Assert.All(smileys, e => Assert.Equal(EmojiCategory.SmileysAndEmotion, e.Category));
    }

    [Fact]
    public void Search_IsCaseInsensitive()
    {
        var lower = EmojiService.Search("heart");
        var upper = EmojiService.Search("HEART");
        Assert.Equal(lower.Count, upper.Count);
    }
}
```

- [ ] **Step 2: Add test project to solution and run — expect failure**

```powershell
dotnet sln add LibWpfControls.Tests/LibWpfControls.Tests.csproj
dotnet test LibWpfControls.Tests/LibWpfControls.Tests.csproj
```

Expected: compilation error — `EmojiService` not found yet.

- [ ] **Step 3: Implement EmojiService**

`LibWpfControls/EmojiPicker/Catalog/EmojiService.cs`:
```csharp
namespace LibWpfControls.EmojiPicker;

public static class EmojiService
{
    // ── Lazy, thread-safe catalog ─────────────────────────────────────────────

    private static readonly Lazy<IReadOnlyList<EmojiItem>> _catalog =
        new(() => EmojiCatalog.All, LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>>> _byCategory =
        new(BuildByCategory, LazyThreadSafetyMode.ExecutionAndPublication);

    // ── Prefix index: built once at first Search() call ──────────────────────
    // Dictionary<prefix, int[]> where int[] are indices into All.
    // "smil" → indices of every emoji that has a keyword starting with "smil".

    private static readonly Lazy<Dictionary<string, int[]>> _index =
        new(BuildIndex, LazyThreadSafetyMode.ExecutionAndPublication);

    // ── Public API ────────────────────────────────────────────────────────────

    public static IReadOnlyList<EmojiItem> All => _catalog.Value;

    public static IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>> ByCategory
        => _byCategory.Value;

    /// <summary>
    /// Returns emojis whose keywords start with <paramref name="query"/>.
    /// Empty/whitespace query returns <see cref="All"/>.
    /// </summary>
    public static IReadOnlyList<EmojiItem> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return All;
        var q = query.Trim().ToLowerInvariant();
        return _index.Value.TryGetValue(q, out var indices)
            ? indices.Select(i => All[i]).ToList()
            : [];
    }

    // ── Private builders ──────────────────────────────────────────────────────

    private static IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>> BuildByCategory()
        => All.GroupBy(e => e.Category)
              .ToDictionary(g => g.Key, g => (IReadOnlyList<EmojiItem>)g.ToList());

    private static Dictionary<string, int[]> BuildIndex()
    {
        var raw = new Dictionary<string, HashSet<int>>(StringComparer.OrdinalIgnoreCase);
        var all = All;
        for (int i = 0; i < all.Count; i++)
        {
            foreach (var keyword in all[i].Keywords)
            {
                // Insert all prefixes: "smile" → "s","sm","smi","smil","smile"
                for (int len = 1; len <= keyword.Length; len++)
                {
                    var prefix = keyword[..len];
                    if (!raw.TryGetValue(prefix, out var set))
                        raw[prefix] = set = [];
                    set.Add(i);
                }
            }
        }
        return raw.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase);
    }
}
```

- [ ] **Step 4: Run tests — expect all pass**

```powershell
dotnet test LibWpfControls.Tests/LibWpfControls.Tests.csproj --verbosity normal
```

Expected: `Passed! - Failed: 0, Passed: 10, Skipped: 0`

- [ ] **Step 5: Commit**

```powershell
git add LibWpfControls/EmojiPicker/Catalog/EmojiService.cs
git add LibWpfControls.Tests/
git commit -m "feat: implement EmojiService with lazy prefix search index; add tests"
```

---

## Task 6 — EmojiPicker control class

**Files:**
- Create: `LibWpfControls/EmojiPicker/EmojiPicker.cs`

- [ ] **Step 1: Create EmojiPicker.cs with all DPs, state, and event registration**

`LibWpfControls/EmojiPicker/EmojiPicker.cs`:
```csharp
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace LibWpfControls.EmojiPicker;

[TemplatePart(Name = "PART_Toggle",    Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_Popup",     Type = typeof(Popup))]
[TemplatePart(Name = "PART_SearchBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_EmojiList", Type = typeof(ListBox))]
public class EmojiPicker : Control
{
    // ── Template part references ──────────────────────────────────────────────
    private ToggleButton? _toggle;
    private Popup?        _popup;
    private TextBox?      _searchBox;
    private ListBox?      _emojiList;

    // ── Internal state (not exposed as DPs) ───────────────────────────────────
    private readonly ObservableCollection<EmojiItem> _displayedEmojis = [];
    private string _searchText = "";

    // ── Static constructor ────────────────────────────────────────────────────
    static EmojiPicker()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(EmojiPicker),
            new FrameworkPropertyMetadata(typeof(EmojiPicker)));
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Contrato mínimo
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty SelectedEmojiProperty =
        DependencyProperty.Register(
            nameof(SelectedEmoji), typeof(string), typeof(EmojiPicker),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedEmojiChanged));

    public string? SelectedEmoji
    {
        get => (string?)GetValue(SelectedEmojiProperty);
        set => SetValue(SelectedEmojiProperty, value);
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(
            nameof(IsOpen), typeof(bool), typeof(EmojiPicker),
            new PropertyMetadata(false, OnIsOpenChanged));

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public static readonly DependencyProperty SelectedCategoryProperty =
        DependencyProperty.Register(
            nameof(SelectedCategory), typeof(EmojiCategory?), typeof(EmojiPicker),
            new PropertyMetadata(EmojiCategory.SmileysAndEmotion, OnSelectedCategoryChanged));

    public EmojiCategory? SelectedCategory
    {
        get => (EmojiCategory?)GetValue(SelectedCategoryProperty);
        set => SetValue(SelectedCategoryProperty, value);
    }

    private static readonly IReadOnlyList<EmojiCategory> _defaultCategories =
        Enum.GetValues<EmojiCategory>().ToList();

    public static readonly DependencyProperty CategoriesProperty =
        DependencyProperty.Register(
            nameof(Categories), typeof(IReadOnlyList<EmojiCategory>), typeof(EmojiPicker),
            new PropertyMetadata(_defaultCategories));

    public IReadOnlyList<EmojiCategory> Categories
    {
        get => (IReadOnlyList<EmojiCategory>)GetValue(CategoriesProperty);
        set => SetValue(CategoriesProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Customización visual
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty PopupPlacementProperty =
        DependencyProperty.Register(
            nameof(PopupPlacement), typeof(PlacementMode), typeof(EmojiPicker),
            new PropertyMetadata(PlacementMode.Bottom));

    public PlacementMode PopupPlacement
    {
        get => (PlacementMode)GetValue(PopupPlacementProperty);
        set => SetValue(PopupPlacementProperty, value);
    }

    public static readonly DependencyProperty PopupWidthProperty =
        DependencyProperty.Register(
            nameof(PopupWidth), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(320.0));

    public double PopupWidth
    {
        get => (double)GetValue(PopupWidthProperty);
        set => SetValue(PopupWidthProperty, value);
    }

    public static readonly DependencyProperty PopupHeightProperty =
        DependencyProperty.Register(
            nameof(PopupHeight), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(360.0));

    public double PopupHeight
    {
        get => (double)GetValue(PopupHeightProperty);
        set => SetValue(PopupHeightProperty, value);
    }

    public static readonly DependencyProperty EmojiSizeProperty =
        DependencyProperty.Register(
            nameof(EmojiSize), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(22.0));

    public double EmojiSize
    {
        get => (double)GetValue(EmojiSizeProperty);
        set => SetValue(EmojiSizeProperty, value);
    }

    public static readonly DependencyProperty ItemSizeProperty =
        DependencyProperty.Register(
            nameof(ItemSize), typeof(double), typeof(EmojiPicker),
            new PropertyMetadata(36.0));

    public double ItemSize
    {
        get => (double)GetValue(ItemSizeProperty);
        set => SetValue(ItemSizeProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DPs — Estilos internos (para autores de templates custom)
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly DependencyProperty SearchBoxStyleProperty =
        DependencyProperty.Register(nameof(SearchBoxStyle), typeof(Style), typeof(EmojiPicker));

    public Style? SearchBoxStyle
    {
        get => (Style?)GetValue(SearchBoxStyleProperty);
        set => SetValue(SearchBoxStyleProperty, value);
    }

    public static readonly DependencyProperty EmojiButtonStyleProperty =
        DependencyProperty.Register(nameof(EmojiButtonStyle), typeof(Style), typeof(EmojiPicker));

    public Style? EmojiButtonStyle
    {
        get => (Style?)GetValue(EmojiButtonStyleProperty);
        set => SetValue(EmojiButtonStyleProperty, value);
    }

    public static readonly DependencyProperty CategoryButtonStyleProperty =
        DependencyProperty.Register(nameof(CategoryButtonStyle), typeof(Style), typeof(EmojiPicker));

    public Style? CategoryButtonStyle
    {
        get => (Style?)GetValue(CategoryButtonStyleProperty);
        set => SetValue(CategoryButtonStyleProperty, value);
    }

    public static readonly DependencyProperty PopupBorderStyleProperty =
        DependencyProperty.Register(nameof(PopupBorderStyle), typeof(Style), typeof(EmojiPicker));

    public Style? PopupBorderStyle
    {
        get => (Style?)GetValue(PopupBorderStyleProperty);
        set => SetValue(PopupBorderStyleProperty, value);
    }

    public static readonly DependencyProperty EmojiListStyleProperty =
        DependencyProperty.Register(nameof(EmojiListStyle), typeof(Style), typeof(EmojiPicker));

    public Style? EmojiListStyle
    {
        get => (Style?)GetValue(EmojiListStyleProperty);
        set => SetValue(EmojiListStyleProperty, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Routed event
    // ═══════════════════════════════════════════════════════════════════════════

    public static readonly RoutedEvent SelectedEmojiChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedEmojiChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<string?>),
            typeof(EmojiPicker));

    public event RoutedPropertyChangedEventHandler<string?> SelectedEmojiChanged
    {
        add    => AddHandler(SelectedEmojiChangedEvent, value);
        remove => RemoveHandler(SelectedEmojiChangedEvent, value);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // DP callbacks
    // ═══════════════════════════════════════════════════════════════════════════

    private static void OnSelectedEmojiChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        picker.RaiseEvent(new RoutedPropertyChangedEventArgs<string?>(
            (string?)e.OldValue, (string?)e.NewValue, SelectedEmojiChangedEvent));
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        bool open = (bool)e.NewValue;
        if (picker._popup is not null)
            picker._popup.IsOpen = open;
        if (open)
            picker._searchBox?.Focus();
    }

    private static void OnSelectedCategoryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EmojiPicker)d;
        if (e.NewValue is EmojiCategory)
        {
            // Switching to a category clears the active search
            picker._searchText = "";
            picker._searchBox?.Clear(); // triggers TextChanged → _searchText="" (no loop, text is already "")
        }
        picker.RefreshDisplayedEmojis();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Template
    // ═══════════════════════════════════════════════════════════════════════════

    public override void OnApplyTemplate()
    {
        // Unsubscribe from any previous template parts (supports re-templating at runtime)
        if (_searchBox is not null) _searchBox.TextChanged -= OnSearchTextChanged;
        if (_emojiList is not null) _emojiList.SelectionChanged -= OnEmojiSelected;
        if (_popup     is not null) _popup.Closed -= OnPopupClosed;

        base.OnApplyTemplate();

        _toggle    = GetTemplateChild("PART_Toggle")    as ToggleButton;
        _popup     = GetTemplateChild("PART_Popup")     as Popup;
        _searchBox = GetTemplateChild("PART_SearchBox") as TextBox;
        _emojiList = GetTemplateChild("PART_EmojiList") as ListBox;

        if (_emojiList is not null)
            _emojiList.ItemsSource = _displayedEmojis;

        if (_searchBox is not null)
            _searchBox.TextChanged += OnSearchTextChanged;

        if (_emojiList is not null)
            _emojiList.SelectionChanged += OnEmojiSelected;

        if (_popup is not null)
            _popup.Closed += OnPopupClosed;

        RefreshDisplayedEmojis();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Keyboard navigation — prepared for v2 (empty stub prevents breaking changes)
    // ═══════════════════════════════════════════════════════════════════════════

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        // v2: Esc closes popup, Enter confirms selection, arrows navigate grid, Tab switches tabs
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Private helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private void RefreshDisplayedEmojis()
    {
        _displayedEmojis.Clear();
        IReadOnlyList<EmojiItem> source;
        if (string.IsNullOrEmpty(_searchText))
        {
            var cat = SelectedCategory ?? EmojiCategory.SmileysAndEmotion;
            source = EmojiService.ByCategory.TryGetValue(cat, out var list) ? list : [];
        }
        else
        {
            source = EmojiService.Search(_searchText);
        }
        foreach (var item in source)
            _displayedEmojis.Add(item);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        _searchText = _searchBox!.Text;
        if (!string.IsNullOrEmpty(_searchText))
            SetCurrentValue(SelectedCategoryProperty, null); // null = search mode active
        RefreshDisplayedEmojis();
    }

    private void OnEmojiSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_emojiList!.SelectedItem is EmojiItem item)
        {
            SelectedEmoji = item.Value;
            SetCurrentValue(IsOpenProperty, false);
            _emojiList.SelectedItem = null; // reset so same emoji can be picked again
        }
    }

    private void OnPopupClosed(object? sender, EventArgs e)
        => SetCurrentValue(IsOpenProperty, false);
}
```

- [ ] **Step 2: Verify build**

```powershell
dotnet build LibWpfControls/LibWpfControls.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Run tests (all should still pass)**

```powershell
dotnet test LibWpfControls.Tests/LibWpfControls.Tests.csproj
```

Expected: `Passed! - Failed: 0, Passed: 10`

- [ ] **Step 4: Commit**

```powershell
git add LibWpfControls/EmojiPicker/EmojiPicker.cs
git commit -m "feat: implement EmojiPicker control class with all DPs, state, and event wiring"
```

---

## Task 7 — Generic.xaml default template

**Files:**
- Modify: `LibWpfControls/Themes/Generic.xaml`

> **Note on Popup bindings:** `{TemplateBinding X}` works for direct children of `Popup` within a `ControlTemplate`. For elements deep inside a Popup's DataTemplate (e.g., emoji TextBlock FontSize), `RelativeSource AncestorType` does **not** traverse the Popup's separate HwndSource visual tree. The default template therefore uses the DP default values (22px emoji, 36px cell) as inline constants. Consumers who need dynamic values should provide a custom `ControlTemplate`.

- [ ] **Step 1: Replace Generic.xaml with the full ControlTemplate**

`LibWpfControls/Themes/Generic.xaml`:
```xml
<ResourceDictionary
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:local="clr-namespace:LibWpfControls.EmojiPicker"
    xmlns:vwp="clr-namespace:WpfToolkit.Controls;assembly=VirtualizingWrapPanel">

    <Style TargetType="{x:Type local:EmojiPicker}">
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="{x:Type local:EmojiPicker}">
                    <Grid>

                        <!-- ── Toggle button ──────────────────────────────────────── -->
                        <ToggleButton x:Name="PART_Toggle"
                                      Width="36" Height="36"
                                      IsChecked="{Binding IsOpen,
                                                  RelativeSource={RelativeSource TemplatedParent},
                                                  Mode=TwoWay}">
                            <ToggleButton.Style>
                                <!-- BasedOn="{x:Null}" prevents MD implicit styles from
                                     overriding our minimal toggle button chrome. -->
                                <Style TargetType="ToggleButton" BasedOn="{x:Null}">
                                    <Setter Property="Cursor"          Value="Hand"/>
                                    <Setter Property="Background"      Value="Transparent"/>
                                    <Setter Property="BorderBrush"     Value="{x:Static SystemColors.ControlDarkBrush}"/>
                                    <Setter Property="BorderThickness" Value="1"/>
                                    <Setter Property="Template">
                                        <Setter.Value>
                                            <ControlTemplate TargetType="ToggleButton">
                                                <Border x:Name="Bd"
                                                        Background="{TemplateBinding Background}"
                                                        BorderBrush="{TemplateBinding BorderBrush}"
                                                        BorderThickness="{TemplateBinding BorderThickness}"
                                                        CornerRadius="4">
                                                    <ContentPresenter HorizontalAlignment="Center"
                                                                      VerticalAlignment="Center"/>
                                                </Border>
                                                <ControlTemplate.Triggers>
                                                    <Trigger Property="IsChecked" Value="True">
                                                        <Setter TargetName="Bd" Property="BorderBrush"
                                                                Value="{x:Static SystemColors.ActiveBorderBrush}"/>
                                                    </Trigger>
                                                    <Trigger Property="IsMouseOver" Value="True">
                                                        <Setter TargetName="Bd" Property="Background"
                                                                Value="{x:Static SystemColors.ControlBrush}"/>
                                                    </Trigger>
                                                </ControlTemplate.Triggers>
                                            </ControlTemplate>
                                        </Setter.Value>
                                    </Setter>
                                </Style>
                            </ToggleButton.Style>
                            <TextBlock Text="{TemplateBinding SelectedEmoji}"
                                       FontFamily="Segoe UI Emoji"
                                       FontSize="20"
                                       VerticalAlignment="Center"
                                       HorizontalAlignment="Center"/>
                        </ToggleButton>

                        <!-- ── Popup ──────────────────────────────────────────────── -->
                        <Popup x:Name="PART_Popup"
                               AllowsTransparency="True"
                               StaysOpen="False"
                               Placement="{TemplateBinding PopupPlacement}"
                               PlacementTarget="{Binding RelativeSource={RelativeSource TemplatedParent}}">
                            <Border ClipToBounds="True"
                                    SnapsToDevicePixels="True"
                                    Background="{x:Static SystemColors.WindowBrush}"
                                    BorderBrush="{x:Static SystemColors.ActiveBorderBrush}"
                                    BorderThickness="1"
                                    MinWidth="280"  MaxWidth="420"
                                    MinHeight="240" MaxHeight="420"
                                    Width="{TemplateBinding PopupWidth}"
                                    Height="{TemplateBinding PopupHeight}">
                                <Border.Resources>
                                    <!-- Neutral styles — override aggressive implicit theme styles
                                         (e.g. MaterialDesignThemes) within this popup scope. -->
                                    <Style TargetType="TextBox" BasedOn="{x:Null}">
                                        <Setter Property="Padding"         Value="4 3"/>
                                        <Setter Property="BorderThickness" Value="1"/>
                                        <Setter Property="BorderBrush"     Value="{x:Static SystemColors.ControlDarkBrush}"/>
                                        <Setter Property="Background"      Value="{x:Static SystemColors.WindowBrush}"/>
                                        <Setter Property="Foreground"      Value="{x:Static SystemColors.ControlTextBrush}"/>
                                    </Style>
                                    <Style TargetType="ListBox" BasedOn="{x:Null}">
                                        <Setter Property="BorderThickness" Value="0"/>
                                        <Setter Property="Background"      Value="Transparent"/>
                                        <Setter Property="Padding"         Value="0"/>
                                        <Setter Property="Foreground"      Value="{x:Static SystemColors.ControlTextBrush}"/>
                                    </Style>
                                    <Style TargetType="ScrollBar"   BasedOn="{x:Null}"/>
                                    <Style TargetType="ScrollViewer" BasedOn="{x:Null}">
                                        <Setter Property="HorizontalScrollBarVisibility" Value="Hidden"/>
                                        <Setter Property="VerticalScrollBarVisibility"   Value="Auto"/>
                                    </Style>
                                </Border.Resources>

                                <Grid>
                                    <Grid.RowDefinitions>
                                        <RowDefinition Height="Auto"/>
                                        <RowDefinition Height="Auto"/>
                                        <RowDefinition Height="*"/>
                                    </Grid.RowDefinitions>

                                    <!-- Row 0: Search box -->
                                    <TextBox x:Name="PART_SearchBox"
                                             Grid.Row="0"
                                             Margin="6 6 6 3"/>

                                    <!-- Row 1: Category tabs (ListBox with horizontal layout) -->
                                    <ListBox Grid.Row="1"
                                             ItemsSource="{TemplateBinding Categories}"
                                             SelectedItem="{Binding SelectedCategory,
                                                            RelativeSource={RelativeSource TemplatedParent},
                                                            Mode=TwoWay}"
                                             Margin="3 0 3 3"
                                             ScrollViewer.HorizontalScrollBarVisibility="Auto"
                                             ScrollViewer.VerticalScrollBarVisibility="Disabled">
                                        <ListBox.ItemsPanel>
                                            <ItemsPanelTemplate>
                                                <StackPanel Orientation="Horizontal"/>
                                            </ItemsPanelTemplate>
                                        </ListBox.ItemsPanel>
                                        <ListBox.ItemContainerStyle>
                                            <Style TargetType="ListBoxItem" BasedOn="{x:Null}">
                                                <Setter Property="Padding"   Value="6 3"/>
                                                <Setter Property="Margin"    Value="1 0"/>
                                                <Setter Property="FontSize"  Value="10"/>
                                                <Setter Property="Cursor"    Value="Hand"/>
                                                <Setter Property="Template">
                                                    <Setter.Value>
                                                        <ControlTemplate TargetType="ListBoxItem">
                                                            <Border x:Name="Bd"
                                                                    Background="Transparent"
                                                                    BorderThickness="0 0 0 2"
                                                                    BorderBrush="Transparent"
                                                                    Padding="{TemplateBinding Padding}">
                                                                <ContentPresenter/>
                                                            </Border>
                                                            <ControlTemplate.Triggers>
                                                                <Trigger Property="IsSelected" Value="True">
                                                                    <Setter TargetName="Bd" Property="BorderBrush"
                                                                            Value="{x:Static SystemColors.ActiveBorderBrush}"/>
                                                                    <Setter TargetName="Bd" Property="Background"
                                                                            Value="{x:Static SystemColors.ControlBrush}"/>
                                                                </Trigger>
                                                                <Trigger Property="IsMouseOver" Value="True">
                                                                    <Setter TargetName="Bd" Property="Background"
                                                                            Value="{x:Static SystemColors.ControlBrush}"/>
                                                                </Trigger>
                                                            </ControlTemplate.Triggers>
                                                        </ControlTemplate>
                                                    </Setter.Value>
                                                </Setter>
                                            </Style>
                                        </ListBox.ItemContainerStyle>
                                        <ListBox.ItemTemplate>
                                            <DataTemplate>
                                                <TextBlock Text="{Binding}"
                                                           FontSize="10"/>
                                            </DataTemplate>
                                        </ListBox.ItemTemplate>
                                    </ListBox>

                                    <!-- Row 2: Emoji grid with virtualizing wrap panel -->
                                    <ListBox x:Name="PART_EmojiList"
                                             Grid.Row="2"
                                             Margin="3 0 3 3"
                                             ScrollViewer.HorizontalScrollBarVisibility="Disabled"
                                             VirtualizingPanel.IsVirtualizing="True"
                                             VirtualizingPanel.VirtualizationMode="Recycling">
                                        <ListBox.ItemsPanel>
                                            <ItemsPanelTemplate>
                                                <!-- ItemWidth/ItemHeight match ItemSize DP default (36).
                                                     Deep DataTemplate bindings via RelativeSource AncestorType
                                                     do not cross the Popup's HwndSource visual tree boundary.
                                                     Override EmojiSize / ItemSize via a custom ControlTemplate. -->
                                                <vwp:VirtualizingWrapPanel
                                                    Orientation="Horizontal"
                                                    ItemWidth="36"
                                                    ItemHeight="36"/>
                                            </ItemsPanelTemplate>
                                        </ListBox.ItemsPanel>
                                        <ListBox.ItemContainerStyle>
                                            <Style TargetType="ListBoxItem" BasedOn="{x:Null}">
                                                <Setter Property="Padding" Value="0"/>
                                                <Setter Property="Margin"  Value="0"/>
                                                <Setter Property="Width"   Value="36"/>
                                                <Setter Property="Height"  Value="36"/>
                                                <Setter Property="HorizontalContentAlignment" Value="Center"/>
                                                <Setter Property="VerticalContentAlignment"   Value="Center"/>
                                                <Setter Property="Template">
                                                    <Setter.Value>
                                                        <ControlTemplate TargetType="ListBoxItem">
                                                            <Border x:Name="Bd"
                                                                    Background="Transparent"
                                                                    CornerRadius="4">
                                                                <ContentPresenter
                                                                    HorizontalAlignment="Center"
                                                                    VerticalAlignment="Center"/>
                                                            </Border>
                                                            <ControlTemplate.Triggers>
                                                                <Trigger Property="IsMouseOver" Value="True">
                                                                    <Setter TargetName="Bd" Property="Background"
                                                                            Value="{x:Static SystemColors.ControlBrush}"/>
                                                                </Trigger>
                                                            </ControlTemplate.Triggers>
                                                        </ControlTemplate>
                                                    </Setter.Value>
                                                </Setter>
                                            </Style>
                                        </ListBox.ItemContainerStyle>
                                        <ListBox.ItemTemplate>
                                            <DataTemplate DataType="{x:Type local:EmojiItem}">
                                                <!-- FontSize matches EmojiSize DP default (22). -->
                                                <TextBlock Text="{Binding Value}"
                                                           FontFamily="Segoe UI Emoji"
                                                           FontSize="22"
                                                           HorizontalAlignment="Center"
                                                           VerticalAlignment="Center"
                                                           ToolTip="{Binding Name}"/>
                                            </DataTemplate>
                                        </ListBox.ItemTemplate>
                                    </ListBox>

                                </Grid>
                            </Border>
                        </Popup>

                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

</ResourceDictionary>
```

- [ ] **Step 2: Verify library builds**

```powershell
dotnet build LibWpfControls/LibWpfControls.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 3: Commit**

```powershell
git add LibWpfControls/Themes/Generic.xaml
git commit -m "feat: add Generic.xaml default ControlTemplate for EmojiPicker"
```

---

## Task 8 — MainApp integration

**Files:**
- Modify: `MainApp/MainApp.csproj`
- Modify: `MainApp/src/4Groups/GroupEditorDialogV.xaml`
- Modify: `MainApp/src/4Groups/GroupEditorDialogV.xaml.cs`
- Modify: `MainApp/src/4Groups/GroupSlotVm.cs`
- Modify: `MainApp/src/4Groups/GroupsV.xaml`
- Modify: `MainApp/src/5Events/EventsV.xaml`

All paths below are relative to `C:\Users\z1705\RiderProjects\Albion App\MainApp\`.

- [ ] **Step 1: Update MainApp.csproj — swap Emoji.Wpf for LibWpfControls**

In `MainApp.csproj`, inside the first `<ItemGroup>` that contains `<ProjectReference>` entries, add:
```xml
<ProjectReference Include="..\..\LibSolutions\LibWpfControls\LibWpfControls.csproj" />
```

In the `<ItemGroup>` that contains `<PackageReference>`, remove:
```xml
<PackageReference Include="Emoji.Wpf" Version="0.3.4" />
```

- [ ] **Step 2: Verify MainApp compiles after reference change (expect errors on emoji usages)**

```powershell
dotnet build "C:/Users/z1705/RiderProjects/Albion App/MainApp/MainApp.csproj"
```

Expected: build errors for `Emoji.Wpf` usages in the 5 files below. This is the starting state — fix them one by one in the next steps.

- [ ] **Step 3: Update GroupEditorDialogV.xaml**

In `src/4Groups/GroupEditorDialogV.xaml`:

Remove the namespace declaration on line 8:
```xml
xmlns:emoji="clr-namespace:Emoji.Wpf;assembly=Emoji.Wpf"
```

Add a new namespace declaration (e.g. after `xmlns:local`):
```xml
xmlns:controls="clr-namespace:LibWpfControls.EmojiPicker;assembly=LibWpfControls"
```

Replace the entire `<Grid Grid.Column="1" ...>` block (lines 107–115) that currently contains `<emoji:Picker .../>`:
```xml
<!-- Before: -->
<Grid Grid.Column="1"
      HorizontalAlignment="Center"
      VerticalAlignment="Center"
      Margin="2 0">
    <emoji:Picker Selection="{Binding Emoji, Mode=TwoWay}" Style="{x:Null}"
                  Width="300" Height="260" />
</Grid>

<!-- After: -->
<controls:EmojiPicker Grid.Column="1"
                       SelectedEmoji="{Binding Emoji, Mode=TwoWay}"
                       HorizontalAlignment="Center"
                       VerticalAlignment="Center"
                       Margin="2 0"/>
```

- [ ] **Step 4: Update GroupEditorDialogV.xaml.cs**

In `src/4Groups/GroupEditorDialogV.xaml.cs`:

Remove `using Emoji.Wpf;`

Remove the two methods at the bottom of the class:
```csharp
private void OnEmojiButtonClick(object sender, System.Windows.RoutedEventArgs e)
{
    if ((sender as System.Windows.FrameworkElement)?.DataContext is GroupSlotVm vm)
        vm.IsPickerOpen = !vm.IsPickerOpen;
}

private void OnEmojiPicked(object sender, EmojiPickedEventArgs e)
{
    if ((sender as System.Windows.FrameworkElement)?.DataContext is GroupSlotVm vm)
        vm.IsPickerOpen = false;
}
```

- [ ] **Step 5: Update GroupSlotVm.cs — remove IsPickerOpen**

In `src/4Groups/GroupSlotVm.cs`, remove this line:
```csharp
[ObservableProperty] private bool _isPickerOpen = false;
```

- [ ] **Step 6: Update GroupsV.xaml — replace emoji:TextBlock**

In `src/4Groups/GroupsV.xaml`:

Remove the namespace on line 9:
```xml
xmlns:emoji="clr-namespace:Emoji.Wpf;assembly=Emoji.Wpf"
```

Replace the `<emoji:TextBlock>` at line 206 with a plain `TextBlock`:
```xml
<!-- Before: -->
<emoji:TextBlock Grid.Column="0"
                 Text="{Binding Emoji}"
                 FontSize="17"
                 HorizontalAlignment="Center"
                 VerticalAlignment="Center"/>

<!-- After: -->
<TextBlock Grid.Column="0"
           Text="{Binding Emoji}"
           FontFamily="Segoe UI Emoji"
           FontSize="17"
           HorizontalAlignment="Center"
           VerticalAlignment="Center"/>
```

- [ ] **Step 7: Update EventsV.xaml — replace emoji:TextBlock**

In `src/5Events/EventsV.xaml`:

Remove the namespace on line 9:
```xml
xmlns:emoji="clr-namespace:Emoji.Wpf;assembly=Emoji.Wpf"
```

Replace the `<emoji:TextBlock>` at line 314 with a plain `TextBlock`:
```xml
<!-- Before: -->
<emoji:TextBlock Grid.Column="0"
                 Text="{Binding Emoji}"
                 FontSize="16"
                 VerticalAlignment="Center"
                 HorizontalAlignment="Center"/>

<!-- After: -->
<TextBlock Grid.Column="0"
           Text="{Binding Emoji}"
           FontFamily="Segoe UI Emoji"
           FontSize="16"
           VerticalAlignment="Center"
           HorizontalAlignment="Center"/>
```

- [ ] **Step 8: Full build — both solutions must succeed**

```powershell
# LibSolutions
dotnet build "C:/Users/z1705/RiderProjects/LibSolutions/LibSolutions.sln"

# MainApp
dotnet build "C:/Users/z1705/RiderProjects/Albion App/MainApp/MainApp.csproj"
```

Expected: both `Build succeeded. 0 Error(s)`

- [ ] **Step 9: Manual smoke test**

Run the app. Open Groups → edit a group → verify:
- Each slot shows a 36×36 toggle button
- Clicking it opens the popup with search box + category tabs + emoji grid
- Typing in the search box filters emojis in real time
- Clicking a category tab switches the visible set
- Clicking an emoji selects it, closes popup, shows it on the toggle button
- In Groups view and Events view, existing emojis render via `Segoe UI Emoji`

- [ ] **Step 10: Commit all changes**

```powershell
# Commit LibSolutions changes
cd "C:/Users/z1705/RiderProjects/LibSolutions"
git add -A
git commit -m "feat: complete EmojiPicker library integration — replaces Emoji.Wpf 0.3.4"

# Commit MainApp changes (separate repo)
cd "C:/Users/z1705/RiderProjects/Albion App"
git add MainApp/MainApp.csproj
git add "MainApp/src/4Groups/GroupEditorDialogV.xaml"
git add "MainApp/src/4Groups/GroupEditorDialogV.xaml.cs"
git add "MainApp/src/4Groups/GroupSlotVm.cs"
git add "MainApp/src/4Groups/GroupsV.xaml"
git add "MainApp/src/5Events/EventsV.xaml"
git commit -m "feat: integrate LibWpfControls EmojiPicker, remove Emoji.Wpf dependency"
```

---

## Self-review notes

- **Spec §3 Prefix Index**: ✅ Built lazily in `EmojiService.BuildIndex()` from generated keywords; all prefixes pre-inserted (length 1..N per keyword).
- **Spec §4 DPs**: ✅ All public DPs present; `SearchText` and `DisplayedEmojis` correctly kept internal.
- **Spec §4 EmojiPickerVm**: ✅ No VM; state lives in `EmojiPicker.cs`.
- **Spec §5 Template**: ✅ `Auto/Auto/*` rows; `Min/MaxWidth/Height` on popup Border; `BasedOn="{x:Null}"` for isolation; `ClipToBounds + SnapsToDevicePixels`.
- **Spec §4 Keyboard hook**: ✅ `OnPreviewKeyDown` override stub in Task 6.
- **Spec §6 MainApp integration**: ✅ All 7 change points covered (csproj, 3 XAML files, 2 code-behind cleanups).
- **Spec §8 Generator**: ✅ Tasks 3+4 cover all 5 generator steps including prefix-index-ready keyword arrays.
- **Generator `EmojiCategory` enum**: Local copy in `Program.cs` mirrors the library enum exactly — keep in sync if categories are ever added.
