namespace LibAlbionData.Clusters;

/// <summary>
/// Índices de bonificaciones de crafting producidos por <see cref="AlbionCraftingModifiersLoader"/>.
///
/// Algoritmo de resolución en 3 pasos:
///   1. Búsqueda directa por ClusterId  → ciudades principales (Lymhurst, Bridgewatch…)
///   2. Búsqueda por grupo (Continent + Biome + Quality) → zonas de Outlands
///   3. Retorna null → zonas sin bonificaciones (RED, YELLOW, SAFE, ROADS)
/// </summary>
public sealed class AlbionCraftingModifiersData
{
    private readonly IReadOnlyDictionary<string, CraftingLocation> _byClusterId;
    private readonly IReadOnlyDictionary<(string Continent, string Biome, string Quality), CraftingLocation> _byGroup;

    internal AlbionCraftingModifiersData(
        IReadOnlyDictionary<string, CraftingLocation> byClusterId,
        IReadOnlyDictionary<(string, string, string), CraftingLocation> byGroup)
    {
        _byClusterId = byClusterId;
        _byGroup     = byGroup;
    }

    /// <summary>
    /// Ciudades que tienen entrada directa por clusterid.
    /// Útil para construir la lista de ciudades sin tener que evaluar cluster por cluster.
    /// </summary>
    public IReadOnlyDictionary<string, CraftingLocation> ByClusterId => _byClusterId;

    /// <summary>
    /// Retorna las bonificaciones de crafting para el cluster dado, o null si no tiene.
    /// </summary>
    public CraftingLocation? GetModifiers(AlbionCluster cluster)
    {
        // Paso 1: ciudad con id directo
        if (_byClusterId.TryGetValue(cluster.ClusterId, out var byId))
            return byId;

        // Paso 2: zona de Outlands por grupo
        if (cluster.Continent is not null &&
            cluster.Biome     is not null &&
            cluster.ClusterQuality is not null)
        {
            var key = (cluster.Continent, cluster.Biome, cluster.ClusterQuality);
            if (_byGroup.TryGetValue(key, out var byGroup))
                return byGroup;
        }

        // Paso 3: sin bonificaciones
        return null;
    }
}
