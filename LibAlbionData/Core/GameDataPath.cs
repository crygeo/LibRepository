using System.Collections.Concurrent;
using LibAlbionData.Interfaces;

namespace LibAlbionData.Core;

/// <summary>
/// Ruta tipada a un archivo de datos del juego Albion Online.
///
/// Diseño deliberado:
///   • El constructor es privado — sólo existen las instancias declaradas aquí.
///     Ningún código externo puede crear rutas arbitrarias; si el juego añade
///     un nuevo archivo, se añade una constante aquí y se actualiza <see cref="All"/>.
///   • <see cref="Resolve"/> y <see cref="Validate"/> son <c>internal</c> —
///     los consumers externos (servicios de datos) no manipulan paths de string,
///     sólo pasan la instancia tipada a <see cref="AlbionData"/>.
///   • La identidad de cada constante es por referencia (singletons) — válido
///     como clave de diccionario sin necesidad de sobreescribir Equals/GetHashCode.
/// </summary>
public sealed class GameDataPath : IPath
{
    private const string BasePath = @"Albion-Online_Data\StreamingAssets\GameData";
    // ── Constantes conocidas ──────────────────────────────────────────────────

    /// <summary>Catálogo completo de ítems, recetas y categorías de tienda.</summary>
    public static readonly GameDataPath Items        = new("items", $@"{BasePath}\items.bin");

    /// <summary>Textos localizados en todos los idiomas del juego.</summary>
    public static readonly GameDataPath Localization = new("localization", $@"{BasePath}\localization.bin");

    /// <summary>Árbol completo de achievements/especializations y sus templates de niveles.</summary>
    public static readonly GameDataPath Achievements = new("achievements", $@"{BasePath}\achievements.bin");

    /// <summary>Todos los mapas del mundo: id, displayname, biome, rareresourcedistribution.</summary>
    public static readonly GameDataPath World = new("world", $@"{BasePath}\cluster\world.bin");

    /// <summary>Bonificaciones de crafting y refinado por mapa o por grupo (continent+biome+quality).</summary>
    public static readonly GameDataPath CraftingModifiers = new("craftingmodifiers", $@"{BasePath}\craftingmodifiers.bin");

    /// <summary>
    /// Todos los archivos conocidos, en el orden en que <see cref="AlbionData"/>
    /// los carga durante <c>OnStartAsync</c>.
    /// Añadir aquí cualquier nuevo archivo junto con su constante.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, GameDataPath> All;

    static GameDataPath()
    {
        var values = new[]
        {
            Items,
            Localization,
            Achievements,
            World,
            CraftingModifiers
        };

        All = values.ToDictionary(x => x.Key);
    }

    // ── Implementación ────────────────────────────────────────────────────────

    public string RelativePath;
    public string Key { get; private set; }

    private GameDataPath(string key, string relativePath)
    {
        RelativePath = relativePath; 
        Key = key; 
        
    }

   

    /// <summary>
    /// Verifica que el archivo existe en la ruta resuelta.
    /// Lanza <see cref="AlbionGamePathInvalidException"/> si no se encuentra.
    /// </summary>
    

    public override string ToString() => RelativePath;
}
