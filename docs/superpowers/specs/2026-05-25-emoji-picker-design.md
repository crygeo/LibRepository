# EmojiPicker — Diseño de componente WPF reutilizable

**Fecha:** 2026-05-25
**Proyecto:** LibSolutions → `LibWpfControls`
**Contexto:** Reemplaza el paquete obsoleto `Emoji.Wpf 0.3.4` en `Albion App`. El control se diseña como librería empresarial reutilizable.

---

## 1. Objetivo

Crear un control WPF templatable (`Control`, no `UserControl`) que permita seleccionar un emoji de un catálogo completo (~4.700 emojis Unicode 15.1), con búsqueda en tiempo real y navegación por categorías. La API pública mínima expone `SelectedEmoji`, `IsOpen` y `SelectedCategory`; el estado interno de búsqueda y filtrado es privado al control. No tiene dependencias de MaterialDesignThemes.

---

## 2. Estructura del proyecto

```
LibSolutions/
└── LibWpfControls/
    ├── LibWpfControls.csproj          (WPF ClassLib, net9.0-windows, UseWpf=true)
    │
    ├── Themes/
    │   └── Generic.xaml               Template default (ResourceDictionary)
    │
    ├── EmojiPicker/
    │   ├── Catalog/
    │   │   ├── EmojiItem.cs           sealed record
    │   │   ├── EmojiCategory.cs       enum 9 grupos Unicode
    │   │   ├── EmojiService.cs        búsqueda O(1) + lazy init
    │   │   └── Generated/             archivos .g.cs — NO editar a mano
    │   │       ├── EmojiCatalog.g.cs
    │   │       ├── EmojiKeywords.g.cs
    │   │       └── UnicodeVersion.g.cs
    │   │
    │   └── EmojiPicker.cs             hereda Control, template parts, DPs, estado interno
    │
    └── tools/
        └── GenerateCatalog/
            ├── Program.cs             Console App one-time: emoji-test.txt → .g.cs
            └── emoji-test.txt         Fuente Unicode (incluida en tools/)

LibWpfControls.csproj (dependencias):
  - net9.0-windows, UseWpf=true
  - CommunityToolkit.Mvvm
  - VirtualizingWrapPanel (misma versión que MainApp)
  - SIN dependencia de MaterialDesignThemes
```

---

## 3. Capa de datos

### `EmojiCategory.cs`
```csharp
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

### `EmojiItem.cs`
```csharp
public sealed record EmojiItem(
    string        Value,      // "😀" — siempre string, nunca char (ZWJ sequences)
    string        Name,       // "grinning face"
    EmojiCategory Category,
    string[]      Keywords);  // ["happy","smile","grin"] — pre-generados
```

### `EmojiService.cs`

Responsabilidades: exponer catálogo y búsqueda con índice de prefijos pre-compilado.

```csharp
public static class EmojiService
{
    public static IReadOnlyList<EmojiItem> All => _catalog.Value;
    public static IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>> ByCategory
        => _byCategory.Value;

    public static IReadOnlyList<EmojiItem> Search(string query);

    // Lazy thread-safe (LazyThreadSafetyMode.ExecutionAndPublication)
    private static readonly Lazy<IReadOnlyList<EmojiItem>>                                   _catalog;
    private static readonly Lazy<IReadOnlyDictionary<EmojiCategory, IReadOnlyList<EmojiItem>>> _byCategory;
    private static readonly Lazy<Dictionary<string, int[]>>                                   _index;
}
```

**Índice de prefijos (Prefix Index):**
- `Dictionary<string, int[]>` — cada key es un prefijo exacto → array de índices en `All`
- El generador pre-computa todas las entradas: por cada keyword se insertan todas sus subcadenas desde longitud 1 hasta la longitud total
- `Search("sm")` es un lookup directo: `_index["sm"]` → `[0, 3, 7, ...]`
- Construido una sola vez al primer acceso; sin iteración en tiempo de búsqueda
- Ejemplos: `"sm"` → 😀😄🙂 / `"hea"` → ❤️💖💘

**Archivos generados:**
| Archivo | Contenido |
|---|---|
| `EmojiCatalog.g.cs` | `EmojiCatalog.All` — `new EmojiItem(...)` por emoji |
| `EmojiKeywords.g.cs` | `internal static class EmojiKeywords` con arrays de keywords |
| `UnicodeVersion.g.cs` | `const string Version`, fecha de generación |

Keywords derivados del nombre del emoji (tokenizado por espacios y guiones) + subgrupo Unicode.

---

## 4. Control `EmojiPicker`

### Herencia y registro de template
```csharp
[TemplatePart(Name = "PART_Toggle",    Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_Popup",     Type = typeof(Popup))]
[TemplatePart(Name = "PART_SearchBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_EmojiList", Type = typeof(ListBox))]
public class EmojiPicker : Control
{
    static EmojiPicker() =>
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(EmojiPicker),
            new FrameworkPropertyMetadata(typeof(EmojiPicker)));
}
```

`AssemblyInfo.cs`:
```csharp
[assembly: ThemeInfo(
    ResourceDictionaryLocation.None,
    ResourceDictionaryLocation.SourceAssembly)]
```

### DependencyProperties públicas — contrato mínimo

| DP | Tipo | Default | Notas |
|---|---|---|---|
| `SelectedEmoji` | `string?` | `null` | `BindsTwoWayByDefault` |
| `IsOpen` | `bool` | `false` | Abre/cierra el popup |
| `SelectedCategory` | `EmojiCategory?` | `SmileysAndEmotion` | Tab activa; `null` = búsqueda activa |
| `Categories` | `IReadOnlyList<EmojiCategory>` | Los 9 valores del enum | Read-only; alimenta el ItemsControl de tabs |

### DependencyProperties públicas — customización visual

| DP | Tipo | Default | Notas |
|---|---|---|---|
| `PopupPlacement` | `PlacementMode` | `Bottom` | Posición del popup respecto al toggle |
| `PopupWidth` | `double` | `320` | Ancho del popup (respeta Min/Max del template) |
| `PopupHeight` | `double` | `360` | Alto del popup (respeta Min/Max del template) |
| `EmojiSize` | `double` | `22` | FontSize del emoji en cada celda |
| `ItemSize` | `double` | `36` | Ancho y alto de cada celda en la grilla |

### DependencyProperties públicas — estilos internos

Permiten que los consumidores apliquen su tema (p.ej. MaterialDesign) a partes específicas sin que los estilos globales implícitos rompan el control por defecto.

| DP | Tipo | Default |
|---|---|---|
| `SearchBoxStyle` | `Style?` | `null` (usa estilo neutro interno) |
| `EmojiButtonStyle` | `Style?` | `null` |
| `CategoryButtonStyle` | `Style?` | `null` |
| `PopupBorderStyle` | `Style?` | `null` |
| `EmojiListStyle` | `Style?` | `null` |

Ejemplo de uso con Material Design:
```xml
<controls:EmojiPicker
    SelectedEmoji="{Binding Emoji, Mode=TwoWay}"
    SearchBoxStyle="{StaticResource MaterialDesignOutlinedTextBox}" />
```

### Estado interno (no público)

El estado de búsqueda y lista filtrada vive directamente en el control. No hay VM intermedio.

```csharp
// Estado interno — no expuesto como DPs
private readonly ObservableCollection<EmojiItem> _displayedEmojis = [];
private string _searchText = "";

private void RefreshDisplayedEmojis()
{
    _displayedEmojis.Clear();
    var results = string.IsNullOrEmpty(_searchText)
        ? EmojiService.ByCategory[SelectedCategory ?? EmojiCategory.SmileysAndEmotion]
        : EmojiService.Search(_searchText);
    foreach (var item in results)
        _displayedEmojis.Add(item);
}
```

`PART_EmojiList.ItemsSource` se asigna a `_displayedEmojis` en `OnApplyTemplate`.

### Evento público
```csharp
public static readonly RoutedEvent SelectedEmojiChangedEvent =
    EventManager.RegisterRoutedEvent(
        nameof(SelectedEmojiChanged),
        RoutingStrategy.Bubble,
        typeof(RoutedPropertyChangedEventHandler<string?>),
        typeof(EmojiPicker));
```

### `OnApplyTemplate`
- Desuscribe handlers de partes previas (soporte re-template en runtime)
- Busca `PART_Toggle`, `PART_Popup`, `PART_SearchBox`, `PART_EmojiList`
- Asigna `PART_EmojiList.ItemsSource = _displayedEmojis`
- Suscribe `TextChanged` en SearchBox → actualiza `_searchText` + `RefreshDisplayedEmojis()`
- Suscribe `SelectionChanged` en EmojiList → `OnEmojiSelected`

### Flujo de interacción
```
Click PART_Toggle  →  IsOpen = true  →  PART_Popup.IsOpen = true
                                      →  PART_SearchBox.Focus()

Escribir en PART_SearchBox
  →  _searchText = e.NewValue
  →  RefreshDisplayedEmojis()
     →  si vacío  →  EmojiService.ByCategory[SelectedCategory]
     →  si ≥ 1ch  →  EmojiService.Search(_searchText)

Click emoji en PART_EmojiList
  →  SelectedEmoji = item.Value
  →  IsOpen = false
  →  Dispara SelectedEmojiChangedEvent

Click tab categoría
  →  SelectedCategory = categoría
  →  _searchText = ""
  →  PART_SearchBox.Clear()
  →  RefreshDisplayedEmojis()
```

### Keyboard navigation (preparado para v2)

El override existe en v1 con el cuerpo vacío para evitar breaking changes al extenderlo:

```csharp
protected override void OnPreviewKeyDown(KeyEventArgs e)
{
    base.OnPreviewKeyDown(e);
    // v2: Esc cierra popup, Enter confirma, flechas navegan grilla, Tab mueve entre tabs
}
```

---

## 5. `Generic.xaml` — Template default

Estructura del `ControlTemplate`:

```
ControlTemplate
└── Grid
    ├── ToggleButton (PART_Toggle)
    │   └── Grid 20×20
    │       ├── TextBlock FontFamily="Segoe UI Emoji" (emoji actual)
    │       └── Path (icono placeholder si vacío)
    └── Popup (PART_Popup)
        Placement={TemplateBinding PopupPlacement}
        └── Border
            ClipToBounds="True"
            SnapsToDevicePixels="True"
            MinWidth="280"  MaxWidth="420"
            MinHeight="240" MaxHeight="420"
            Width={TemplateBinding PopupWidth}
            Height={TemplateBinding PopupHeight}
            └── Grid
                ├── Row 0 (Auto):  TextBox (PART_SearchBox)
                │                  Style={TemplateBinding SearchBoxStyle}
                ├── Row 1 (Auto):  ItemsControl (tabs de categorías)
                │                  ItemsSource={TemplateBinding Categories}
                │                  └── ToggleButton por categoría
                │                      Style={TemplateBinding CategoryButtonStyle}
                └── Row 2 (*):    ListBox (PART_EmojiList)
                                   Style={TemplateBinding EmojiListStyle}
                                   └── VirtualizingWrapPanel
                                       ItemWidth={TemplateBinding ItemSize}
                                       ItemHeight={TemplateBinding ItemSize}
                                       VirtualizationMode=Recycling
                                       └── DataTemplate
                                           └── TextBlock FontFamily="Segoe UI Emoji"
                                                        FontSize={TemplateBinding EmojiSize}
                                                        ToolTip={Binding Name}
```

- Los `RowDefinition` usan `Height="Auto"` para las dos primeras filas y `Height="*"` para la lista
- Ningún tamaño fijo en el template; los valores por defecto vienen de las DPs visuales
- El template no usa ningún recurso dinámico de MaterialDesignThemes
- Colores declarados como `SystemColors` para máxima portabilidad

---

## 6. Theming / Styling

El control está diseñado para ser neutral y robusto frente a temas globales agresivos:

- **Sin dependencia de MaterialDesignThemes**: ningún `DynamicResource` de MD en `Generic.xaml`
- **Estilos implícitos no afectan partes internas**: el template asigna explícitamente los estilos internos (o los deja en `null` para usar los neutros propios del control), evitando que los estilos globales implícitos de MD o Fluent sobreescriban los controles internos
- **Popup protegido**: `ClipToBounds="True"` y `SnapsToDevicePixels="True"` en el `Border` evitan desbordamientos visuales causados por temas que inyectan padding o márgenes

Los consumidores tienen tres niveles de customización:

| Nivel | Mecanismo |
|---|---|
| Completo | Proveer un `ControlTemplate` propio |
| Parcial | Sobreescribir DPs de estilos (`SearchBoxStyle`, etc.) |
| Visual | Ajustar DPs de tamaño (`PopupWidth`, `EmojiSize`, etc.) |

---

## 7. Integración con Albion App / MainApp

### Cambios en MainApp
1. Eliminar `<PackageReference Include="Emoji.Wpf" Version="0.3.4"/>`
2. Agregar `<ProjectReference Include="..\..\LibSolutions\LibWpfControls\LibWpfControls.csproj"/>`
3. Eliminar `xmlns:emoji` de `GroupEditorDialogV.xaml`, `GroupsV.xaml`, `EventsV.xaml`
4. Reemplazar bloques de botón+popup en `GroupEditorDialogV.xaml`:
   ```xml
   xmlns:controls="clr-namespace:LibWpfControls.EmojiPicker;assembly=LibWpfControls"

   <controls:EmojiPicker Grid.Column="1"
                          SelectedEmoji="{Binding Emoji, Mode=TwoWay}"
                          HorizontalAlignment="Center"
                          VerticalAlignment="Center"/>
   ```
5. `GroupEditorDialogV.xaml.cs`: eliminar `OnEmojiButtonClick`, `OnEmojiPicked`, `using Emoji.Wpf`
6. `GroupSlotVm.cs`: eliminar `IsPickerOpen`
7. `GroupsV.xaml` y `EventsV.xaml`: TextBlocks de emoji cambian a `FontFamily="Segoe UI Emoji"` plain

---

## 8. Fuera de scope (v1)

- Skin tone variations
- Recientes / favoritos
- Búsqueda por keywords en idiomas distintos al inglés
- Animaciones de apertura del popup
- Soporte de accesibilidad (AutomationPeer) — pendiente v2
- Keyboard navigation completa (Esc / Enter / flechas) — preparado con override vacío

---

## 9. Script generador (`tools/GenerateCatalog`)

Console App `net9.0` (sin WPF). Entrada: `emoji-test.txt` (Unicode 15.1).

Pasos:
1. Parsear grupos (`# group:`) y subgrupos (`# subgroup:`)
2. Por cada línea de emoji `fully-qualified`: extraer codepoints → `string` (via `char.ConvertFromUtf32`), nombre, grupo, subgrupo
3. Derivar keywords: tokenizar nombre + subgrupo, lowercase, deduplicar
4. Para cada keyword generar todas las subcadenas prefijo (longitud 1..N) → construir el prefix index `Dictionary<string, int[]>`
5. Emitir `EmojiCatalog.g.cs`, `EmojiKeywords.g.cs`, `UnicodeVersion.g.cs`

Ejecución:
```bash
dotnet run --project tools/GenerateCatalog -- \
  --input emoji-test.txt \
  --output ../EmojiPicker/Catalog/Generated/
```
