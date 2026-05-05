namespace LibAlbionData.Interfaces;

/// <summary>
/// Proveedor en-memoria caché de assets cargados.
/// Interfaz de acceso después de cargar.
/// </summary>
public interface IAssetProvider
{
    IReadOnlyList<T> GetItems<T>() where T : class;
    IReadOnlyList<T> GetRecipes<T>() where T : class;
    IReadOnlyList<T> GetMaps<T>() where T : class;
    byte[]? GetItemImage(int itemId);
    
    void ClearCache();
    DateTime GetLastLoadTime();
}