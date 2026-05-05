// LibAlbionData/Core/IGameDataLoader.cs
namespace LibAlbionData.Interfaces;

/// <summary>
/// Cargador maestro de datos del juego desde filesystem.
/// Agnóstico de formato: maneja DB, JSON, CSV, etc internamente.
/// </summary>
public interface IGameDataLoader
{
    /// <summary>Carga items del dataset.</summary>
    Task<IReadOnlyList<T>> LoadItemsAsync<T>(
        string dataPath,
        CancellationToken ct = default)
        where T : class;

    /// <summary>Carga recetas.</summary>
    Task<IReadOnlyList<T>> LoadRecipesAsync<T>(
        string dataPath,
        CancellationToken ct = default)
        where T : class;

    /// <summary>Carga mapas.</summary>
    Task<IReadOnlyList<T>> LoadMapsAsync<T>(
        string dataPath,
        CancellationToken ct = default)
        where T : class;

    /// <summary>Carga imágenes de items (PNG, sprites).</summary>
    Task<IReadOnlyDictionary<int, byte[]>> LoadItemImagesAsync(
        string imagePath,
        CancellationToken ct = default);
}

